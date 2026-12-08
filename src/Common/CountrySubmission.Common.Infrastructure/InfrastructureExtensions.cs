using System.Text.Json.Serialization;
using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Common.Infrastructure.Middleware;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;

namespace CountrySubmission.Common.Infrastructure;

/// <summary>Registers everything that is not specific to one application.</summary>
public static class InfrastructureExtensions
{
    public const string IntegrationTestEnvironment = "IntegrationTest";

    private const string ApiTitle = "Country Document Submission API";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IHostEnvironment environment)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddHealthChecks();

        AddAuthentication(services, environment);
        AddErrorHandling(services);
        AddControllers(services);

        return services;
    }

    public static WebApplication UseInfrastructure(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", ApiTitle));
        }

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapHealthChecks("/health").AllowAnonymous();

        return app;
    }

    /// <summary>Adds the title and the development authentication header to the OpenAPI document.</summary>
    public static OpenApiOptions DescribeApi(this OpenApiOptions options) =>
        options.AddDocumentTransformer((document, _, _) =>
        {
            const string scheme = DevelopmentAuthenticationHandler.SchemeName;

            document.Info = new OpenApiInfo
            {
                Title = ApiTitle,
                Version = "v1",
                Description =
                    "Two-step workflow: Country Decision, then Country Distribution. " +
                    "Use Authorize to set X-User-Id to one of the demo users listed in the README."
            };

            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[scheme] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Name = DevelopmentAuthenticationHandler.HeaderName,
                Description = "Development only. Example: 20000000-0000-0000-0000-000000000001 (Alice)."
            };
            document.Security =
            [
                new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(scheme, document)] = [] }
            ];

            return Task.CompletedTask;
        });

    /// <summary>
    /// Refuses to start outside development and tests. Failing at startup is deliberate: a deployment without a real
    /// identity provider must not fall back to trusting a header.
    /// </summary>
    private static void AddAuthentication(IServiceCollection services, IHostEnvironment environment)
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

        // Closed by default: an endpoint is public only if it says so.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
    }

    /// <summary>Every error body carries a machine-readable code, including those produced by the framework.</summary>
    private static void AddErrorHandling(IServiceCollection services)
    {
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions.TryAdd(
                ErrorCodes.PropertyName,
                GetDefaultErrorCode(context.ProblemDetails.Status)));
    }

    private static void AddControllers(IServiceCollection services)
    {
        services.AddControllers().AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());

            // Raw parser messages reveal internal type names.
            options.AllowInputFormatterExceptionMessages = false;
        });

        // The OpenAPI generator reads these options rather than the MVC ones above.
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    }

    private static string GetDefaultErrorCode(int? status) => status switch
    {
        StatusCodes.Status400BadRequest => ErrorCodes.InvalidRequest,
        StatusCodes.Status401Unauthorized => ErrorCodes.Unauthenticated,
        StatusCodes.Status403Forbidden => ErrorCodes.Forbidden,
        StatusCodes.Status404NotFound => ErrorCodes.NotFound,
        StatusCodes.Status405MethodNotAllowed => ErrorCodes.MethodNotAllowed,
        StatusCodes.Status413PayloadTooLarge => ErrorCodes.RequestTooLarge,
        StatusCodes.Status415UnsupportedMediaType => ErrorCodes.UnsupportedMediaType,
        _ => ErrorCodes.Unknown
    };
}
