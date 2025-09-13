using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Http;
using Serilog;

namespace autoTrans.Services
{
    /// <summary>
    /// Test service for Dependency Injection compatibility in WinUI 3
    /// Tests all DI patterns used in AutoTrans WPF version
    /// </summary>
    public class DependencyInjectionTestService
    {
        public class DITestResult
        {
            public bool ServiceCollectionSuccess { get; set; }
            public bool ServiceProviderSuccess { get; set; }
            public bool LoggingSuccess { get; set; }
            public bool HttpClientSuccess { get; set; }
            public bool SerilogSuccess { get; set; }
            public bool SingletonSuccess { get; set; }
            public bool TransientSuccess { get; set; }
            public bool ScopedSuccess { get; set; }
            public string ErrorMessage { get; set; } = string.Empty;
            public string Details { get; set; } = string.Empty;
        }

        /// <summary>
        /// Test all Dependency Injection patterns for WinUI 3 compatibility
        /// </summary>
        public static DITestResult TestAllPatterns()
        {
            var result = new DITestResult();
            var details = new System.Text.StringBuilder();

            try
            {
                // Test 1: ServiceCollection Creation
                details.AppendLine("🔧 Testing ServiceCollection creation...");
                result.ServiceCollectionSuccess = TestServiceCollection(details);

                // Test 2: ServiceProvider Build
                details.AppendLine("🏗️ Testing ServiceProvider build...");
                result.ServiceProviderSuccess = TestServiceProvider(details);

                // Test 3: Microsoft.Extensions.Logging
                details.AppendLine("📝 Testing Microsoft.Extensions.Logging...");
                result.LoggingSuccess = TestLogging(details);

                // Test 4: HttpClient Factory
                details.AppendLine("🌐 Testing HttpClient factory...");
                result.HttpClientSuccess = TestHttpClient(details);

                // Test 5: Serilog Integration
                details.AppendLine("📊 Testing Serilog integration...");
                result.SerilogSuccess = TestSerilog(details);

                // Test 6: Service Lifetimes
                details.AppendLine("⏱️ Testing service lifetimes...");
                var lifetimeResults = TestServiceLifetimes(details);
                result.SingletonSuccess = lifetimeResults.singleton;
                result.TransientSuccess = lifetimeResults.transient;
                result.ScopedSuccess = lifetimeResults.scoped;

                result.Details = details.ToString();
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                result.Details = details.ToString() + $"\n❌ FATAL ERROR: {ex.Message}";
            }

            return result;
        }

        private static bool TestServiceCollection(System.Text.StringBuilder details)
        {
            try
            {
                var services = new ServiceCollection();
                if (services != null)
                {
                    details.AppendLine("✅ ServiceCollection: Successfully created");
                    return true;
                }
                else
                {
                    details.AppendLine("❌ ServiceCollection: Creation returned null");
                    return false;
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ ServiceCollection: Exception - {ex.Message}");
                return false;
            }
        }

        private static bool TestServiceProvider(System.Text.StringBuilder details)
        {
            try
            {
                var services = new ServiceCollection();
                services.AddTransient<TestService>();
                
                var serviceProvider = services.BuildServiceProvider();
                if (serviceProvider != null)
                {
                    details.AppendLine("✅ ServiceProvider: Successfully built");
                    
                    // Test service resolution
                    var testService = serviceProvider.GetRequiredService<TestService>();
                    if (testService != null)
                    {
                        details.AppendLine("✅ ServiceProvider: Service resolution successful");
                        return true;
                    }
                    else
                    {
                        details.AppendLine("❌ ServiceProvider: Service resolution failed");
                        return false;
                    }
                }
                else
                {
                    details.AppendLine("❌ ServiceProvider: Build returned null");
                    return false;
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ ServiceProvider: Exception - {ex.Message}");
                return false;
            }
        }

        private static bool TestLogging(System.Text.StringBuilder details)
        {
            try
            {
                var services = new ServiceCollection();
                services.AddLogging(builder =>
                {
                    builder.ClearProviders();
                    // Skip AddConsole for WinUI 3 - not available
                });

                var serviceProvider = services.BuildServiceProvider();
                var logger = serviceProvider.GetRequiredService<ILogger<DependencyInjectionTestService>>();
                
                if (logger != null)
                {
                    logger.LogInformation("Test log message from WinUI 3");
                    details.AppendLine("✅ Logging: Microsoft.Extensions.Logging working");
                    return true;
                }
                else
                {
                    details.AppendLine("❌ Logging: Logger resolution failed");
                    return false;
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ Logging: Exception - {ex.Message}");
                return false;
            }
        }

        private static bool TestHttpClient(System.Text.StringBuilder details)
        {
            try
            {
                var services = new ServiceCollection();
                services.AddHttpClient();

                var serviceProvider = services.BuildServiceProvider();
                var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
                
                if (httpClientFactory != null)
                {
                    var httpClient = httpClientFactory.CreateClient();
                    if (httpClient != null)
                    {
                        details.AppendLine("✅ HttpClient: Factory and client creation successful");
                        return true;
                    }
                    else
                    {
                        details.AppendLine("❌ HttpClient: Client creation failed");
                        return false;
                    }
                }
                else
                {
                    details.AppendLine("❌ HttpClient: Factory resolution failed");
                    return false;
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ HttpClient: Exception - {ex.Message}");
                return false;
            }
        }

        private static bool TestSerilog(System.Text.StringBuilder details)
        {
            try
            {
                // Configure Serilog
                Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.Information()
                    .WriteTo.Console()
                    .CreateLogger();

                var services = new ServiceCollection();
                services.AddLogging(builder =>
                {
                    builder.ClearProviders();
                    builder.AddSerilog();
                });

                var serviceProvider = services.BuildServiceProvider();
                var logger = serviceProvider.GetRequiredService<ILogger<DependencyInjectionTestService>>();
                
                if (logger != null)
                {
                    logger.LogInformation("Test Serilog message from WinUI 3");
                    details.AppendLine("✅ Serilog: Integration with Microsoft.Extensions.Logging successful");
                    return true;
                }
                else
                {
                    details.AppendLine("❌ Serilog: Logger resolution failed");
                    return false;
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ Serilog: Exception - {ex.Message}");
                return false;
            }
        }

        private static (bool singleton, bool transient, bool scoped) TestServiceLifetimes(System.Text.StringBuilder details)
        {
            bool singletonSuccess = false;
            bool transientSuccess = false;
            bool scopedSuccess = false;

            try
            {
                var services = new ServiceCollection();
                services.AddSingleton<TestService>();
                services.AddTransient<TestService>();
                services.AddScoped<TestService>();

                var serviceProvider = services.BuildServiceProvider();

                // Test Singleton
                var singleton1 = serviceProvider.GetRequiredService<TestService>();
                var singleton2 = serviceProvider.GetRequiredService<TestService>();
                singletonSuccess = ReferenceEquals(singleton1, singleton2);
                details.AppendLine($"{(singletonSuccess ? "✅" : "❌")} Singleton: Same instance check");

                // Test Transient
                var transient1 = serviceProvider.GetRequiredService<TestService>();
                var transient2 = serviceProvider.GetRequiredService<TestService>();
                transientSuccess = !ReferenceEquals(transient1, transient2);
                details.AppendLine($"{(transientSuccess ? "✅" : "❌")} Transient: Different instance check");

                // Test Scoped (in WinUI 3 context)
                using (var scope = serviceProvider.CreateScope())
                {
                    var scoped1 = scope.ServiceProvider.GetRequiredService<TestService>();
                    var scoped2 = scope.ServiceProvider.GetRequiredService<TestService>();
                    scopedSuccess = ReferenceEquals(scoped1, scoped2);
                    details.AppendLine($"{(scopedSuccess ? "✅" : "❌")} Scoped: Same instance within scope check");
                }
            }
            catch (Exception ex)
            {
                details.AppendLine($"❌ Service Lifetimes: Exception - {ex.Message}");
            }

            return (singletonSuccess, transientSuccess, scopedSuccess);
        }

        // Test service class
        public class TestService
        {
            public string Id { get; } = Guid.NewGuid().ToString();
        }
    }
}
