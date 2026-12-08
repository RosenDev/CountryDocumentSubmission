using CountrySubmission.Common.Configuration;
using CountrySubmission.Common.Infrastructure.Middleware;
using CountrySubmission.Submissions;
using CountrySubmission.Submissions.Contracts.Models;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.IntegrationTests;

/// <summary>Keeps the application reachable through its contracts only, and the shared projects independent of it.</summary>
public sealed class ArchitectureTests
{
    [Fact]
    public void Application_exposes_nothing_but_its_registration() =>
        Assert.Equal([typeof(SubmissionsExtensions)], typeof(SubmissionsExtensions).Assembly.GetExportedTypes());

    [Fact]
    public void Api_contains_only_controllers() =>
        Assert.All(
            typeof(Program).Assembly.GetExportedTypes().Where(type => type != typeof(Program)),
            type => Assert.True(type.IsAssignableTo(typeof(ControllerBase)), $"{type} is not a controller."));

    [Theory]
    [InlineData(typeof(SubmissionDto), "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "CountrySubmission.")]
    [InlineData(typeof(ApiExceptionHandler), "CountrySubmission.Submissions", "Microsoft.EntityFrameworkCore")]
    [InlineData(typeof(DatabaseOptions), "CountrySubmission.Submissions", "Microsoft.AspNetCore")]
    [InlineData(typeof(Program), "Microsoft.EntityFrameworkCore", "Npgsql")]
    public void Project_does_not_depend_on(Type typeInProject, params string[] forbiddenPrefixes) =>
        Assert.DoesNotContain(
            typeInProject.Assembly.GetReferencedAssemblies().Select(reference => reference.Name!),
            name => forbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
}
