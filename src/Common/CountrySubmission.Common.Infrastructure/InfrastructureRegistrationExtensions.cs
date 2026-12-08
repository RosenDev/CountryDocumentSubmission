using System.Text;
using System.Text.Json.Serialization;
using CountrySubmission.Common.Infrastructure.Authentication;
using CountrySubmission.Common.Infrastructure.Exceptions;
using CountrySubmission.Common.Infrastructure.Middleware;
using CountrySubmission.Common.Infrastructure.OpenApi;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CountrySubmission.Common.Infrastructure;

public static class InfrastructureRegistrationExtensions
{
    public const string IntegrationTestEnvironment = "IntegrationTest";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IHostEnvironment environment)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddHealthChecks();

        AddAuthentication(services, environment);
        AddControllers(services);
        AddErrorHandling(services);
        services.AddOpenApi(options => options.AddDocumentTransformer<ApiDocumentTransformer>());

        return services;
    }

    public static WebApplication UseInfrastructure(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", ApiDocumentTransformer.Title));
        }

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapHealthChecks("/health").AllowAnonymous();

        return app;
    }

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
                ErrorCodes.FromStatusCode(context.ProblemDetails.Status)));
        services.AddSingleton<IProblemDetailsWriter, FallbackProblemDetailsWriter>();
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
}
