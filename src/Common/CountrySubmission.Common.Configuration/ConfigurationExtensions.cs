using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.Common.Configuration;

public static class ConfigurationExtensions
{
    /// <summary>Binds every options class to its section in appsettings.json and validates it at startup.</summary>
    public static IServiceCollection AddConfigurationOptions(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
