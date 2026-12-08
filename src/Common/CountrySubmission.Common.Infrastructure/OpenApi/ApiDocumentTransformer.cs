using CountrySubmission.Common.Infrastructure.Authentication;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CountrySubmission.Common.Infrastructure.OpenApi;

internal sealed class ApiDocumentTransformer : IOpenApiDocumentTransformer
{
    public const string Title = "Country Document Submission API";

    private const string Scheme = DevelopmentAuthenticationHandler.SchemeName;

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = Title,
            Version = "v1",
            Description =
                "Two-step workflow: Country Decision, then Country Distribution. " +
                "Use Authorize to set X-User-Id to one of the demo users listed in the README."
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[Scheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = DevelopmentAuthenticationHandler.HeaderName,
            Description = "Development only. Example: 20000000-0000-0000-0000-000000000001 (Alice)."
        };
        document.Security =
        [
            new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(Scheme, document)] = [] }
        ];

        return Task.CompletedTask;
    }
}
