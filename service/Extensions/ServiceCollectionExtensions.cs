using service.Models;
using service.Services;

namespace service.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCallAutomationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure options
        services.Configure<CallAutomationOptions>(configuration.GetSection(CallAutomationOptions.SectionName));
        services.Configure<SpeechServiceOptions>(configuration.GetSection(SpeechServiceOptions.SectionName));
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));

        // Register services
        services.AddSingleton<IStorageService, StorageService>();
        services.AddSingleton<ISpeechService, SpeechService>();
        services.AddSingleton<ICallAutomationService, CallAutomationService>();

        return services;
    }

    public static IServiceCollection AddConfigurationValidation(this IServiceCollection services)
    {
        services.AddOptions<CallAutomationOptions>()
            .BindConfiguration(CallAutomationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<SpeechServiceOptions>()
            .BindConfiguration(SpeechServiceOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<StorageOptions>()
            .BindConfiguration(StorageOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
