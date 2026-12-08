using Microsoft.AspNetCore.Authentication;

namespace CountrySubmission.Api.Authentication;

public static class AuthenticationSetup
{
    public const string IntegrationTestEnvironment = "IntegrationTest";

    /// <summary>
    /// Refuses to start outside development and tests. Failing at startup is deliberate: a deployment without a real
    /// identity provider must not fall back to trusting a header.
    /// </summary>
    public static IServiceCollection AddApiAuthentication(this IServiceCollection services, IHostEnvironment environment)
    {
        if (!environment.IsDevelopment() && !environment.IsEnvironment(IntegrationTestEnvironment))
        {
            throw new InvalidOperationException(
                $"No authentication is configured for the '{environment.EnvironmentName}' environment. " +
                "Register a JWT bearer scheme backed by an identity provider before deploying.");
        }

        services
            .AddAuthentication(DevelopmentAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
                DevelopmentAuthenticationHandler.SchemeName,
                configureOptions: null);

        return services;
    }
}
