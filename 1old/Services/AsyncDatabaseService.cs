using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AutoTrans.POC.Services
{
    /// <summary>
    /// Async Database Service - WPF/C# solution cho lag issues từ 1old
    /// Chứng minh async/await pattern giải quyết UI blocking
    /// </summary>
    public class AsyncDatabaseService : IDisposable
    {
        private readonly Random _random = new Random();
        private bool _disposed = false;

        // Same mock data như MockDatabaseService
        private readonly Dictionary<string, string> _configTable = new Dictionary<string, string>
        {
            ["auto_logout_days"] = "30",
            ["max_acc_login_per_device"] = "1", 
            ["max_acc_register_per_device"] = "3",
            ["trial_minutes"] = "10100",
            ["ver"] = "ver0.1"
        };

        private readonly Dictionary<int, MockUser> _usersTable = new Dictionary<int, MockUser>
        {
            [733] = new MockUser 
            { 
                Id = 733, 
                Email = "hokhatvong92@gmail.com", 
                Status = "trial", 
                TrialTimeRemaining = "0 giây",
                LastLoginDeviceId = "306A0B84CDFDFC62906AF4179742E4152B2C25C2753FC8E3262C066FA8BB5952",
                LastLoginIp = "192.168.1.14"
            }
        };

        private readonly Dictionary<int, MockDevice> _devicesTable = new Dictionary<int, MockDevice>
        {
            [269] = new MockDevice
            {
                Id = 269,
                ActiveUserId = 733,
                HardwareFingerprint = "306A0B84CDFDFC62906AF4179742E4152B2C25C2753FC8E3262C066FA8BB5952",
                DeviceName = "PC",
                OsInfo = "Windows 11",
                IpAddress = "192.168.1.14",
                AccountRegisterCount = 2
            }
        };

        /// <summary>
        /// ASYNC version của checkAccountBlockedSync() - KHÔNG chặn UI
        /// </summary>
        public async Task<MockOperationResult> CheckAccountBlockedAsync(int userId)
        {
            var startTime = DateTime.Now;
            
            // ASYNC: Task.Delay thay vì Thread.Sleep → không chặn UI thread
            await Task.Delay(_random.Next(500, 801)); // Same duration, nhưng async
            
            var endTime = DateTime.Now;
            var duration = endTime - startTime;

            bool isBlocked = false; // Mock: user không bị block
            
            return new MockOperationResult
            {
                Success = true,
                Duration = duration,
                OperationName = "CheckAccountBlockedAsync",
                Data = new { UserId = userId, IsBlocked = isBlocked }
            };
        }

        /// <summary>
        /// ASYNC version của validateDeviceSession() - KHÔNG chặn UI
        /// </summary>
        public async Task<MockOperationResult> ValidateDeviceSessionAsync(int userId)
        {
            var startTime = DateTime.Now;
            
            // ASYNC: Multiple operations chạy parallel thay vì sequential
            var tasks = new List<Task>
            {
                Task.Delay(_random.Next(300, 401)), // Get user data
                Task.Delay(_random.Next(200, 301)), // Get device data  
                Task.Delay(_random.Next(300, 501))  // Update device session
            };
            
            // Chạy parallel → faster + không chặn UI
            await Task.WhenAll(tasks);
            
            var endTime = DateTime.Now;
            var duration = endTime - startTime;

            return new MockOperationResult
            {
                Success = true,
                Duration = duration,
                OperationName = "ValidateDeviceSessionAsync",
                Data = new { UserId = userId, DeviceValid = true }
            };
        }

        /// <summary>
        /// ASYNC version của checkAccountStatus() - KHÔNG chặn UI
        /// </summary>
        public async Task<MockOperationResult> CheckAccountStatusAsync(int userId)
        {
            var startTime = DateTime.Now;
            
            // ASYNC: Task.Delay thay vì Thread.Sleep
            await Task.Delay(_random.Next(400, 601));
            
            var endTime = DateTime.Now;
            var duration = endTime - startTime;

            return new MockOperationResult
            {
                Success = true,
                Duration = duration,
                OperationName = "CheckAccountStatusAsync", 
                Data = new { UserId = userId, Status = "trial", TrialTimeLeft = "0 giây" }
            };
        }

        /// <summary>
        /// ASYNC version của updateTrialTime() - KHÔNG chặn UI
        /// </summary>
        public async Task<MockOperationResult> UpdateTrialTimeAsync(int userId, long secondsLeft)
        {
            var startTime = DateTime.Now;
            
            // ASYNC: Task.Delay thay vì Thread.Sleep
            await Task.Delay(_random.Next(300, 501));
            
            var endTime = DateTime.Now;
            var duration = endTime - startTime;

            // Update mock data
            if (_usersTable.ContainsKey(userId))
            {
                _usersTable[userId].TrialTimeRemaining = FormatSecondsToText(secondsLeft);
            }

            return new MockOperationResult
            {
                Success = true,
                Duration = duration,
                OperationName = "UpdateTrialTimeAsync",
                Data = new { UserId = userId, SecondsLeft = secondsLeft }
            };
        }

        /// <summary>
        /// ASYNC version của getConfig() - KHÔNG chặn UI
        /// </summary>
        public async Task<MockOperationResult> GetConfigAsync(string key, string defaultValue = "")
        {
            var startTime = DateTime.Now;
            
            // ASYNC: Task.Delay thay vì Thread.Sleep
            await Task.Delay(_random.Next(200, 401));
            
            var endTime = DateTime.Now;
            var duration = endTime - startTime;

            string value = _configTable.ContainsKey(key) ? _configTable[key] : defaultValue;

            return new MockOperationResult
            {
                Success = true,
                Duration = duration,
                OperationName = "GetConfigAsync",
                Data = new { Key = key, Value = value }
            };
        }

        /// <summary>
        /// ASYNC version của complete onAccountCheckTimer() sequence
        /// WPF/C# solution: UI luôn responsive trong suốt quá trình
        /// </summary>
        public async Task<List<MockOperationResult>> SimulateAccountCheckTimerAsync(int userId)
        {
            var results = new List<MockOperationResult>();
            var totalStartTime = DateTime.Now;

            // ASYNC sequence - UI không bị chặn:
            // 1. PRIORITY #1: Async block check
            var blockResult = await CheckAccountBlockedAsync(userId);
            results.Add(blockResult);

            if (!(bool)((dynamic)blockResult.Data).IsBlocked)
            {
                // 2. Chạy parallel thay vì sequential → faster
                var parallelTasks = new List<Task<MockOperationResult>>
                {
                    ValidateDeviceSessionAsync(userId), // Device check
                    CheckAccountStatusAsync(userId),    // Trial check
                    UpdateTrialTimeAsync(userId, 0)     // Trial update
                };
                
                // Chạy parallel → giảm total time + UI không lag
                var parallelResults = await Task.WhenAll(parallelTasks);
                results.AddRange(parallelResults);
            }

            var totalEndTime = DateTime.Now;
            var totalDuration = totalEndTime - totalStartTime;

            // Add summary result
            results.Add(new MockOperationResult
            {
                Success = true,
                Duration = totalDuration,
                OperationName = "AccountCheckTimerAsync_Complete",
                Data = new { TotalOperations = results.Count, TotalDurationMs = totalDuration.TotalMilliseconds, Mode = "ASYNC" }
            });

            return results;
        }

        private string FormatSecondsToText(long totalSeconds)
        {
            if (totalSeconds <= 0) return "0 giây";
            
            var timeSpan = TimeSpan.FromSeconds(totalSeconds);
            return $"{timeSpan.Days} ngày {timeSpan.Hours} giờ {timeSpan.Minutes} phút {timeSpan.Seconds} giây";
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
            }
        }
    }
}
