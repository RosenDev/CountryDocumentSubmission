using CountrySubmission.Application.Common;
using CountrySubmission.Application.Features.Audit;
using CountrySubmission.Application.Features.Distribution;
using CountrySubmission.Application.Features.Documents.Commands;
using CountrySubmission.Application.Features.Documents.Queries;
using CountrySubmission.Application.Features.Reviewers;
using CountrySubmission.Application.Features.Submissions.Commands;
using CountrySubmission.Application.Features.Submissions.Queries;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CountrySubmission.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<SubmissionAccess>();

        // Commands
        services.AddScoped<CreateSubmissionHandler>();
        services.AddScoped<UploadDocumentHandler>();
        services.AddScoped<AssignReviewerHandler>();
        services.AddScoped<SubmitForReviewHandler>();
        services.AddScoped<ApproveSubmissionHandler>();
        services.AddScoped<ReturnSubmissionHandler>();
        services.AddScoped<CompleteDistributionHandler>();

        // Queries
        services.AddScoped<GetSubmissionHandler>();
        services.AddScoped<GetSubmissionsHandler>();
        services.AddScoped<GetDecisionAttemptsHandler>();
        services.AddScoped<GetDraftDocumentHandler>();
        services.AddScoped<GetDocumentSnapshotsHandler>();
        services.AddScoped<GetSnapshotContentHandler>();
        services.AddScoped<GetAuditHistoryHandler>();
        services.AddScoped<GetEligibleReviewersHandler>();
        services.AddScoped<GetRecipientsHandler>();

        return services;
    }
}
