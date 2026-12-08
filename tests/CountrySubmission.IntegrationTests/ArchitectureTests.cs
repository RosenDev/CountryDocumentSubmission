using CountrySubmission.Common.Configuration;
using CountrySubmission.Common.Infrastructure.Middleware;
using CountrySubmission.Submissions;
using CountrySubmission.Submissions.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.IntegrationTests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Application_exposes_nothing_but_its_registration() =>
        Assert.Equal([typeof(SubmissionsRegistrationExtensions)], typeof(SubmissionsRegistrationExtensions).Assembly.GetExportedTypes());

    [Fact]
    public void Api_contains_only_controllers() =>
        Assert.All(
            typeof(Program).Assembly.GetExportedTypes().Where(type => type != typeof(Program)),
            type => Assert.True(type.IsAssignableTo(typeof(ControllerBase)), $"{type} is not a controller."));

    [Fact]
    public void Every_controller_declares_that_it_requires_authentication() =>
        Assert.All(
            typeof(Program).Assembly.GetExportedTypes().Where(type => type.IsAssignableTo(typeof(ControllerBase))),
            type => Assert.True(type.IsDefined(typeof(AuthorizeAttribute), inherit: true), $"{type} has no [Authorize]."));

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
