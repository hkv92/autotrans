using System;
using Microsoft.Extensions.DependencyInjection;
using AutoTrans.Core.Interfaces;
using AutoTrans.Core.Services;
using AutoTrans.Infrastructure.Services;
using AutoTrans.Infrastructure.Repositories;
using AutoTrans.Infrastructure.Cache;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Views;

namespace AutoTrans.Infrastructure.DependencyInjection
{
    /// <summary>
    /// LEGACY Extension methods - DEPRECATED
    /// Use HybridServiceCollectionExtensions instead
    /// </summary>
    [Obsolete("Use HybridServiceCollectionExtensions instead")]
    public static class LegacyServiceCollectionExtensions
    {
        /// <summary>
        /// Đăng ký tất cả services cho ứng dụng - Enterprise Architecture
        ///
        /// ARCHITECTURE LAYERS:
        /// 1. Repository Layer: FileSettingsRepository (Data Access)
        /// 2. Cache Layer: InMemorySettingsCacheService (RAM Cache)
        /// 3. Manager Layer: SettingsManager (Business Logic)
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

            // ===== ENTERPRISE ARCHITECTURE SERVICES =====

            // Repository Layer - Data Access
            services.AddSingleton<ISettingsRepository, FileSettingsRepository>();

            // Cache Layer - In-Memory Cache
            services.AddSingleton<ISettingsCacheService, InMemorySettingsCacheService>();

            // Manager Layer - Business Logic Orchestration
            services.AddSingleton<ISettingsManager, SettingsManager>();

            // ===== OTHER SERVICES =====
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
            // Legacy services removed - now using Enterprise Architecture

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

    // Legacy services removed - now using pure Enterprise Architecture
}
