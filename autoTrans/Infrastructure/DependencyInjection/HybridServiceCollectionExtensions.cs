using System;
using Microsoft.Extensions.DependencyInjection;
using AutoTrans.Core.Interfaces;
using AutoTrans.Infrastructure.Factories;
using AutoTrans.Infrastructure.Services;
using AutoTrans.Infrastructure.Utils;
using AutoTrans.Presentation.ViewModels;
using AutoTrans.Presentation.Views;
using AutoTrans.Presentation.Services;

namespace AutoTrans.Infrastructure.DependencyInjection
{
    /// <summary>
    /// Hybrid Service Registration - chỉ đăng ký Global Services cần DI lifecycle
    /// Business Services sử dụng Factory Pattern để tiết kiệm RAM
    /// </summary>
    public static class HybridServiceCollectionExtensions
    {
        /// <summary>
        /// Đăng ký chỉ Global Services cần DI lifecycle management
        /// Business Services được tạo qua ServiceFactory
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <returns>Service collection để chain calls</returns>
        public static IServiceCollection AddHybridAutoTransServices(this IServiceCollection services)
        {
            // ===== GLOBAL SERVICES - CẦN DI LIFECYCLE =====
            
            // Global Keyboard Hook - cần proper disposal
            services.AddScoped<IShortcutService, ShortcutService>();
            
            // Global Clipboard Monitoring - cần proper disposal
            services.AddScoped<IClipboardService, ClipboardService>();

            // ===== BUSINESS SERVICES - FACTORY CREATED =====

            // Settings Manager - cần cho TranslationPopupViewModel
            services.AddSingleton<ISettingsManager>(provider =>
                ServiceFactory.CreateSettingsManager());

            // Translation Service - cần cho ViewModels
            services.AddSingleton<ITranslationService>(provider =>
                ServiceFactory.CreateTranslationService());

            // Language Service - cần cho ViewModels
            services.AddSingleton<ILanguageService>(provider =>
                ServiceFactory.CreateLanguageService());

            // Translation History Service - cần cho MainViewModel
            services.AddSingleton<ITranslationHistoryService>(provider =>
                ServiceFactory.CreateTranslationHistoryService());

            // Text Selection Manager - cần cho MainWindowViewModel
            services.AddSingleton<TextSelectionManager>(provider =>
                ServiceFactory.CreateTextSelectionManager());

            // UI Service Integrator - cần cho MainWindow
            services.AddSingleton<UIServiceIntegrator>(provider =>
                ServiceFactory.CreateUIServiceIntegrator(
                    provider.GetRequiredService<IShortcutService>(),
                    provider.GetRequiredService<IClipboardService>(),
                    provider));

            // ===== SINGLETON UI COMPONENTS - CẦN DI LIFECYCLE =====
            
            // Singleton UI components cần careful lifecycle management
            services.AddSingleton<TranslationPopupViewModel>(); // Singleton để tái sử dụng
            services.AddSingleton<TranslationPopup>(); // Singleton để tái sử dụng

            // ===== TRANSIENT VIEWS - LIGHTWEIGHT =====
            
            // MainWindow và ViewModel - transient vì được tạo 1 lần
            services.AddTransient<MainWindow>();
            services.AddTransient<MainWindowViewModel>();
            // MainViewModel removed - không được sử dụng trong app hiện tại

            return services;
        }

        /// <summary>
        /// Đăng ký services cho testing - hybrid approach
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <returns>Service collection để chain calls</returns>
        public static IServiceCollection AddHybridAutoTransTestServices(this IServiceCollection services)
        {
            // Global services vẫn cần DI cho testing
            services.AddScoped<IShortcutService, ShortcutService>();
            services.AddScoped<IClipboardService, ClipboardService>();

            // ViewModels cho testing
            services.AddTransient<MainViewModel>();
            services.AddTransient<MainWindowViewModel>();

            return services;
        }
    }

    /// <summary>
    /// Legacy ServiceCollectionExtensions - DEPRECATED
    /// Sử dụng HybridServiceCollectionExtensions thay thế
    /// </summary>
    [Obsolete("Use HybridServiceCollectionExtensions.AddHybridAutoTransServices() instead")]
    public static class ServiceCollectionExtensions
    {
        [Obsolete("Use HybridServiceCollectionExtensions.AddHybridAutoTransServices() instead")]
        public static IServiceCollection AddAutoTransServices(this IServiceCollection services)
        {
            // Redirect to hybrid approach
            return services.AddHybridAutoTransServices();
        }

        [Obsolete("Use HybridServiceCollectionExtensions.AddHybridAutoTransTestServices() instead")]
        public static IServiceCollection AddAutoTransTestServices(this IServiceCollection services)
        {
            // Redirect to hybrid approach
            return services.AddHybridAutoTransTestServices();
        }
    }
}
