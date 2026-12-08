using System.Text;
using System.Text.Json.Serialization;
using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Common.Infrastructure.Middleware;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;

namespace CountrySubmission.Common.Infrastructure;

public static class InfrastructureRegistrationExtensions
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
        AddApiDocumentation(services);
        services.AddSingleton<IProblemDetailsWriter, FallbackProblemDetailsWriter>();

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

    private static void AddApiDocumentation(IServiceCollection services) =>
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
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
        }));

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

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
    }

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
        services.AddControllers(AcceptOnlyUtf8Json).AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());

            options.AllowInputFormatterExceptionMessages = false;
        });

        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    }

    private static void AcceptOnlyUtf8Json(MvcOptions options)
    {
        foreach (var formatter in options.InputFormatters.OfType<SystemTextJsonInputFormatter>())
        {
            formatter.SupportedEncodings.Clear();
            formatter.SupportedEncodings.Add(Encoding.UTF8);
        }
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
