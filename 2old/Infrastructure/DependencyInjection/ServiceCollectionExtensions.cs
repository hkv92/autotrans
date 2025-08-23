using System;
using Microsoft.Extensions.DependencyInjection;
using AutoTrans.Core.Interfaces;
using AutoTrans.Infrastructure.Services;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Views;

namespace AutoTrans.Infrastructure.DependencyInjection
{
    /// <summary>
    /// Extension methods để cấu hình Dependency Injection
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Đăng ký tất cả services cho ứng dụng
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <returns>Service collection để chain calls</returns>
        public static IServiceCollection AddAutoTransServices(this IServiceCollection services)
        {
            // Đăng ký Core Services (Interfaces)
            // Enterprise TranslationService với HttpClient configuration
            services.AddHttpClient<TranslationService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.Add("User-Agent",
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
            });

            // Google Translation Service - now primary service for both detection and translation
            services.AddScoped<GoogleTranslationService>();

            services.AddScoped<ITranslationService, TranslationService>();
            services.AddScoped<ITranslationHistoryService, LocalTranslationHistoryService>();

            // Keep mock service for testing
            services.AddScoped<MockTranslationService>();

            // Đăng ký các services mới cho MainWindow
            services.AddScoped<IUserSettingsService, UserSettingsService>();
            services.AddScoped<ILanguageService, LanguageService>();
            services.AddScoped<IShortcutService, ShortcutService>();

            // Đăng ký ClipboardService và UIServiceIntegrator (từ 3old pattern)
            services.AddScoped<IClipboardService, ClipboardService>();
            services.AddScoped<AutoTrans.Presentation.Services.UIServiceIntegrator>();

            // Đăng ký ViewModels
            services.AddTransient<MainViewModel>();
            services.AddTransient<MainWindowViewModel>();
            services.AddSingleton<TranslationPopupViewModel>(); // Singleton để tái sử dụng

            // Đăng ký Views
            services.AddTransient<MainWindow>();
            services.AddSingleton<TranslationPopup>(); // Singleton để tái sử dụng

            // Đăng ký các services khác
            services.AddSingleton<IConfigurationService, ConfigurationService>();

            return services;
        }

        /// <summary>
        /// Đăng ký các services cho testing (mock implementations)
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <returns>Service collection để chain calls</returns>
        public static IServiceCollection AddAutoTransTestServices(this IServiceCollection services)
        {
            // Đăng ký mock services cho testing
            services.AddScoped<ITranslationService, MockTranslationService>();
            services.AddScoped<ITranslationHistoryService, MockTranslationHistoryService>();

            // Đăng ký ViewModels
            services.AddTransient<MainViewModel>();

            return services;
        }
    }

    /// <summary>
    /// Interface cho configuration service
    /// </summary>
    public interface IConfigurationService
    {
        T GetValue<T>(string key, T defaultValue = default!);
        void SetValue<T>(string key, T value);
        void Save();
    }
}
