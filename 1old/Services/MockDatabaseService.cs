using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AutoTrans.POC.Services
{
    /// <summary>
    /// Mock Database Service để mô phỏng lag issues từ 1old project
    /// Tái tạo chính xác các synchronous operations gây UI blocking 1.8-3.4s
    /// </summary>
    public class MockDatabaseService : IDisposable
    {
        private readonly Random _random = new Random();
        private bool _disposed = false;

        // Mock data structures tương tự Supabase tables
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
        /// Mô phỏng checkAccountBlockedSync() từ 1old - gây lag 500-800ms
        /// Đây là operation đầu tiên trong onAccountCheckTimer()
        /// </summary>
        public MockOperationResult CheckAccountBlockedSync(int userId)
        {
            var startTime = DateTime.Now;
            
            // Mô phỏng synchronous network call với QEventLoop.exec()
            // Trong 1old: QEventLoop loop; loop.exec(); - blocks UI thread
            Thread.Sleep(_random.Next(500, 801)); // 500-800ms lag
            
            var endTime = DateTime.Now;
            var duration = endTime - startTime;

            bool isBlocked = false; // Mock: user không bị block
            
            return new MockOperationResult
            {
                Success = true,
                Duration = duration,
                OperationName = "CheckAccountBlockedSync",
                Data = new { UserId = userId, IsBlocked = isBlocked }
            };
        }

        /// <summary>
        /// Mô phỏng validateDeviceSession() từ 1old - gây lag 800-1200ms
        /// Multiple synchronous database calls cho device validation
        /// </summary>
        public MockOperationResult ValidateDeviceSession(int userId)
        {
            var startTime = DateTime.Now;
            
            // Mô phỏng multiple synchronous calls:
            // 1. Get user data (300-400ms)
            Thread.Sleep(_random.Next(300, 401));
            
            // 2. Get device data (200-300ms) 
            Thread.Sleep(_random.Next(200, 301));
            
            // 3. Update device session (300-500ms)
            Thread.Sleep(_random.Next(300, 501));
            
            var endTime = DateTime.Now;
            var duration = endTime - startTime;

            return new MockOperationResult
            {
                Success = true,
                Duration = duration,
                OperationName = "ValidateDeviceSession",
                Data = new { UserId = userId, DeviceValid = true }
            };
        }

        /// <summary>
        /// Mô phỏng checkAccountStatus() từ 1old - gây lag 400-600ms
        /// Trial time check và database update
        /// </summary>
        public MockOperationResult CheckAccountStatus(int userId)
        {
            var startTime = DateTime.Now;
            
            // Mô phỏng trial time calculation và database update
            Thread.Sleep(_random.Next(400, 601)); // 400-600ms lag
            
            var endTime = DateTime.Now;
            var duration = endTime - startTime;

            return new MockOperationResult
            {
                Success = true,
                Duration = duration,
                OperationName = "CheckAccountStatus", 
                Data = new { UserId = userId, Status = "trial", TrialTimeLeft = "0 giây" }
            };
        }

        /// <summary>
        /// Mô phỏng updateTrialTime() từ 1old - gây lag 300-500ms
        /// Database PATCH operation với synchronous wait
        /// </summary>
        public MockOperationResult UpdateTrialTime(int userId, long secondsLeft)
        {
            var startTime = DateTime.Now;
            
            // Mô phỏng PATCH request với QEventLoop.exec()
            Thread.Sleep(_random.Next(300, 501)); // 300-500ms lag
            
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
                OperationName = "UpdateTrialTime",
                Data = new { UserId = userId, SecondsLeft = secondsLeft }
            };
        }

        /// <summary>
        /// Mô phỏng getConfig() từ 1old - gây lag 200-400ms
        /// Synchronous config read operations
        /// </summary>
        public MockOperationResult GetConfig(string key, string defaultValue = "")
        {
            var startTime = DateTime.Now;
            
            // Mô phỏng synchronous config read
            Thread.Sleep(_random.Next(200, 401)); // 200-400ms lag
            
            var endTime = DateTime.Now;
            var duration = endTime - startTime;

            string value = _configTable.ContainsKey(key) ? _configTable[key] : defaultValue;

            return new MockOperationResult
            {
                Success = true,
                Duration = duration,
                OperationName = "GetConfig",
                Data = new { Key = key, Value = value }
            };
        }

        /// <summary>
        /// Simulate complete onAccountCheckTimer() sequence từ 1old
        /// Chạy tuần tự tất cả operations như trong 1old (synchronous blocking)
        /// </summary>
        public List<MockOperationResult> SimulateAccountCheckTimer(int userId)
        {
            var results = new List<MockOperationResult>();
            var totalStartTime = DateTime.Now;

            // Sequence giống hệt 1old onAccountCheckTimer():
            // 1. PRIORITY #1: Synchronous block check - IMMEDIATE STOP if blocked
            var blockResult = CheckAccountBlockedSync(userId);
            results.Add(blockResult);

            if (!(bool)((dynamic)blockResult.Data).IsBlocked)
            {
                // 2. Continue with other checks only if NOT blocked
                results.Add(ValidateDeviceSession(userId)); // Device check
                results.Add(CheckAccountStatus(userId));     // Trial check
                results.Add(UpdateTrialTime(userId, 0));     // Trial update
            }

            var totalEndTime = DateTime.Now;
            var totalDuration = totalEndTime - totalStartTime;

            // Add summary result
            results.Add(new MockOperationResult
            {
                Success = true,
                Duration = totalDuration,
                OperationName = "AccountCheckTimer_Complete",
                Data = new { TotalOperations = results.Count, TotalDurationMs = totalDuration.TotalMilliseconds }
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

    /// <summary>
    /// Result object cho mock database operations
    /// </summary>
    public class MockOperationResult
    {
        public bool Success { get; set; }
        public TimeSpan Duration { get; set; }
        public string OperationName { get; set; }
        public object Data { get; set; }
    }

    /// <summary>
    /// Mock user data structure
    /// </summary>
    public class MockUser
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public string Status { get; set; }
        public string TrialTimeRemaining { get; set; }
        public string LastLoginDeviceId { get; set; }
        public string LastLoginIp { get; set; }
    }

    /// <summary>
    /// Mock device data structure  
    /// </summary>
    public class MockDevice
    {
        public int Id { get; set; }
        public int ActiveUserId { get; set; }
        public string HardwareFingerprint { get; set; }
        public string DeviceName { get; set; }
        public string OsInfo { get; set; }
        public string IpAddress { get; set; }
        public int AccountRegisterCount { get; set; }
    }
}
