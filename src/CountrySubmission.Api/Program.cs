using System.Text.Json.Serialization;
using CountrySubmission.Api.Authentication;
using CountrySubmission.Api.Authorization;
using CountrySubmission.Api.Configuration;
using CountrySubmission.Api.Middleware;
using CountrySubmission.Application;
using CountrySubmission.Application.Abstractions;
using CountrySubmission.Infrastructure;
using CountrySubmission.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder.Services.AddApiAuthentication(builder.Environment);
builder.Services.AddAuthorizationBuilder()
    // Closed by default: an endpoint is public only if it says so.
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddScoped<IAuthorizationHandler, SubmissionAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, CountryAuthorizationHandler>();
builder.Services.AddScoped<IResourceAuthorizer, ResourceAuthorizer>();

builder.Services.AddApiProblemDetails();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    // Raw parser messages reveal internal type names.
    options.AllowInputFormatterExceptionMessages = false;
});

// The OpenAPI generator reads these options rather than the MVC ones above.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddApiDocumentation();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Country Document Submission API"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

// Both switches are off unless configured: production neither migrates itself nor receives demo users.
await app.Services.InitializeDatabaseAsync(
    applyMigrations: app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"),
    seedDemoData: app.Configuration.GetValue<bool>("Database:SeedDemoData"));

await app.RunAsync();
