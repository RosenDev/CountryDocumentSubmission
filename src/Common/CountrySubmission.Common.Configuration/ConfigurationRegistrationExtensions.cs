using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.Common.Configuration;

public static class ConfigurationRegistrationExtensions
{
    public static IServiceCollection AddConfigurationOptions(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
