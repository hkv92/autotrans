using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Models;
using Microsoft.Extensions.Logging;

namespace AutoTrans.Infrastructure.Services
{
    /// <summary>
    /// Mock implementation của IShortcutService cho testing và development
    /// </summary>
    public class MockShortcutService : IShortcutService
    {
        private readonly ILogger<MockShortcutService> _logger;
        private readonly Dictionary<string, ShortcutConfiguration> _registeredShortcuts;
        private bool _isRunning;

        public MockShortcutService(ILogger<MockShortcutService> logger)
        {
            _logger = logger;
            _registeredShortcuts = new Dictionary<string, ShortcutConfiguration>();
        }

        public event EventHandler<ShortcutPressedEventArgs>? ShortcutPressed;
        public event EventHandler<string>? DebugMessage;
        public event EventHandler<FnKeyDetectedEventArgs>? FnKeyDetected;
        public event EventHandler<KeyboardDebugEventArgs>? KeyboardDebugMessage;
        public event EventHandler<ShortcutCapturedEventArgs>? ShortcutCaptured;

        public bool IsRunning => _isRunning;
        public bool IsLearningMode { get; private set; } = false;
        public int? LearnedFnKey { get; private set; } = null;

        public async Task<bool> RegisterShortcutAsync(string shortcutName, ShortcutConfiguration configuration)
        {
            try
            {
                await Task.Delay(10); // Simulate async operation
                
                if (string.IsNullOrWhiteSpace(shortcutName) || configuration == null)
                {
                    _logger.LogWarning("Invalid shortcut registration parameters");
                    return false;
                }

                if (!ValidateShortcut(configuration))
                {
                    _logger.LogWarning($"Invalid shortcut configuration for {shortcutName}");
                    return false;
                }

                _registeredShortcuts[shortcutName] = configuration;
                _logger.LogDebug($"Mock shortcut registered: {shortcutName} -> {configuration.DisplayText}");
                
                OnDebugMessage($"✅ SHORTCUT: Registered {shortcutName} -> {configuration.DisplayText}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to register shortcut {shortcutName}");
                return false;
            }
        }

        public async Task<bool> UnregisterShortcutAsync(string shortcutName)
        {
            try
            {
                await Task.Delay(10);
                
                if (_registeredShortcuts.Remove(shortcutName))
                {
                    _logger.LogDebug($"Mock shortcut unregistered: {shortcutName}");
                    OnDebugMessage($"❌ SHORTCUT: Unregistered {shortcutName}");
                    return true;
                }
                
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to unregister shortcut {shortcutName}");
                return false;
            }
        }

        public async Task<Dictionary<string, ShortcutConfiguration>> GetRegisteredShortcutsAsync()
        {
            await Task.Delay(10);
            return new Dictionary<string, ShortcutConfiguration>(_registeredShortcuts);
        }

        public ShortcutConfiguration ParseShortcutText(string shortcutText)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(shortcutText))
                    return new ShortcutConfiguration();

                var config = new ShortcutConfiguration
                {
                    DisplayText = shortcutText,
                    Name = shortcutText,
                    Description = $"Parsed from: {shortcutText}",
                    IsEnabled = true
                };

                // Simple parsing - in real implementation this would parse actual key codes
                var parts = shortcutText.Split('+');
                foreach (var part in parts)
                {
                    var trimmed = part.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        // Mock key codes - in real implementation these would be actual VK codes
                        var mockKeyCode = trimmed.GetHashCode() % 256;
                        config.AddKey(Math.Abs(mockKeyCode));
                    }
                }

                return config;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to parse shortcut text: {shortcutText}");
                return new ShortcutConfiguration();
            }
        }

        public string FormatShortcutText(ShortcutConfiguration configuration)
        {
            if (configuration == null || !configuration.KeyCodes.Any())
                return string.Empty;

            return configuration.DisplayText ?? "Unknown Shortcut";
        }

        public bool ValidateShortcut(ShortcutConfiguration configuration)
        {
            if (configuration == null)
                return false;

            if (string.IsNullOrWhiteSpace(configuration.DisplayText))
                return false;

            if (configuration.KeyCodes.Count == 0)
                return false;

            return true;
        }

        public async Task<bool> HasShortcutConflictAsync(ShortcutConfiguration configuration)
        {
            await Task.Delay(10);
            
            // Mock implementation - always return false (no conflicts)
            // In real implementation, this would check for actual key conflicts
            return false;
        }

        public async Task<bool> StartAsync()
        {
            try
            {
                await Task.Delay(100); // Simulate startup time
                _isRunning = true;
                _logger.LogInformation("Mock shortcut service started");
                OnDebugMessage("🚀 SHORTCUT SERVICE: Mock service started successfully");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start mock shortcut service");
                return false;
            }
        }

        public async Task<bool> StopAsync()
        {
            try
            {
                await Task.Delay(50); // Simulate shutdown time
                _isRunning = false;
                _registeredShortcuts.Clear();
                _logger.LogInformation("Mock shortcut service stopped");
                OnDebugMessage("🛑 SHORTCUT SERVICE: Mock service stopped");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to stop mock shortcut service");
                return false;
            }
        }

        public async Task<FnKeyLearningResult> LearnFnKeyAsync(CancellationToken cancellationToken = default)
        {
            var startTime = DateTime.UtcNow;

            try
            {
                IsLearningMode = true;
                _logger.LogInformation("Starting mock Fn key learning...");

                // Fire debug event
                KeyboardDebugMessage?.Invoke(this, new KeyboardDebugEventArgs
                {
                    Message = "🔍 Mock Fn key learning started",
                    Level = Core.Models.LogLevel.Information
                });

                await Task.Delay(2000, cancellationToken); // Simulate learning time

                // Mock Fn key code
                int mockFnKey = 255;
                LearnedFnKey = mockFnKey;

                // Fire Fn detected event
                FnKeyDetected?.Invoke(this, new FnKeyDetectedEventArgs
                {
                    VirtualKeyCode = mockFnKey,
                    KeyName = "Fn_Mock",
                    IsLearningMode = true,
                    Context = new Dictionary<string, object>
                    {
                        ["IsMock"] = true,
                        ["Method"] = "MockShortcutService.LearnFnKeyAsync"
                    }
                });

                _logger.LogInformation("Mock Fn key learned: {FnKey}", mockFnKey);
                OnDebugMessage($"🔍 FN KEY: Mock detection completed - Key code: {mockFnKey}");

                return new FnKeyLearningResult
                {
                    IsSuccess = true,
                    LearnedKeyCode = mockFnKey,
                    KeyName = "Fn_Mock",
                    LearningDuration = DateTime.UtcNow - startTime,
                    Metadata = new Dictionary<string, object>
                    {
                        ["IsMock"] = true,
                        ["Provider"] = "MockShortcutService"
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to learn Fn key");
                OnDebugMessage("❌ FN KEY: Mock detection failed");

                return new FnKeyLearningResult
                {
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    LearningDuration = DateTime.UtcNow - startTime
                };
            }
            finally
            {
                IsLearningMode = false;
            }
        }

        public async Task<ServiceHealthResult> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var startTime = DateTime.UtcNow;
                await Task.Delay(50, cancellationToken);

                return new ServiceHealthResult
                {
                    ServiceName = "MockShortcutService",
                    Status = HealthStatus.Healthy,
                    Description = "Mock shortcut service is always healthy",
                    ResponseTime = DateTime.UtcNow - startTime,
                    Details = new Dictionary<string, object>
                    {
                        ["IsMock"] = true,
                        ["RegisteredShortcuts"] = _registeredShortcuts.Count
                    }
                };
            }
            catch (Exception ex)
            {
                return new ServiceHealthResult
                {
                    ServiceName = "MockShortcutService",
                    Status = HealthStatus.Unhealthy,
                    Description = ex.Message
                };
            }
        }

        public async Task PauseShortcutProcessingAsync(string reason)
        {
            try
            {
                await Task.Delay(10); // Simulate async operation
                _logger.LogInformation("🔒 Mock pausing shortcut processing: {Reason}", reason);
                OnDebugMessage($"🔒 SHORTCUT PROCESSING: Mock paused - {reason}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in mock pause shortcut processing");
            }
        }

        public async Task ResumeShortcutProcessingAsync(string reason)
        {
            try
            {
                await Task.Delay(10); // Simulate async operation
                _logger.LogInformation("🔓 Mock resuming shortcut processing: {Reason}", reason);
                OnDebugMessage($"🔓 SHORTCUT PROCESSING: Mock resumed - {reason}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in mock resume shortcut processing");
            }
        }

        private void OnDebugMessage(string message)
        {
            DebugMessage?.Invoke(this, message);
        }

        private void OnShortcutPressed(string shortcutName, ShortcutConfiguration configuration)
        {
            var args = new ShortcutPressedEventArgs
            {
                ShortcutName = shortcutName,
                Shortcut = new ShortcutDefinition
                {
                    Name = shortcutName,
                    Description = $"Mock shortcut: {shortcutName}",
                    Action = new ShortcutAction
                    {
                        ActionType = "Mock",
                        Parameters = new Dictionary<string, object>
                        {
                            ["OriginalConfiguration"] = configuration
                        }
                    }
                },
                Keys = new HashSet<int>(), // Mock empty keys
                Timestamp = DateTime.UtcNow
            };

            ShortcutPressed?.Invoke(this, args);
        }

        private void OnShortcutCaptured(HashSet<int> capturedKeys)
        {
            try
            {
                var args = new ShortcutCapturedEventArgs(capturedKeys);
                ShortcutCaptured?.Invoke(this, args);
                _logger.LogDebug("Mock shortcut captured with {Count} keys", capturedKeys.Count);
                OnDebugMessage($"🎯 SHORTCUT CAPTURED: Mock captured {capturedKeys.Count} keys");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error firing mock shortcut captured event");
            }
        }
    }
}
