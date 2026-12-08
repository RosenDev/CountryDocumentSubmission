using CountrySubmission.Common.Configuration;
using CountrySubmission.Common.Infrastructure;
using CountrySubmission.Submissions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddConfigurationOptions();
builder.Services.AddInfrastructure(builder.Environment);
builder.Services.AddOpenApi(options => options.DescribeApi());
builder.Services.AddSubmissions();

var app = builder.Build();

app.UseInfrastructure();

await app.Services.InitializeSubmissionsDatabaseAsync();
await app.RunAsync();
