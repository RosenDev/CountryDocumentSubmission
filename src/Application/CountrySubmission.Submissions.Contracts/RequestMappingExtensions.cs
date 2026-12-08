using CountrySubmission.Submissions.Contracts.Commands;
using CountrySubmission.Submissions.Contracts.Models;

namespace CountrySubmission.Submissions.Contracts;

/// <summary>
/// Maps request bodies to commands. Required values are nullable in the requests so that a missing one is reported
/// as missing; model validation has already rejected those by the time a mapping runs.
/// </summary>
public static class RequestMappingExtensions
{
    public static CreateSubmissionCommand ToCommand(this CreateSubmissionRequest request) =>
        new(request.CountryId!.Value);

    public static AssignReviewerCommand ToCommand(this AssignReviewerRequest request, Guid submissionId) =>
        new(submissionId, request.ReviewerId!.Value);

    public static ApproveSubmissionCommand ToCommand(this ApproveSubmissionRequest request, Guid submissionId) =>
        new(submissionId, request.DecisionAttemptId!.Value);

    public static ReturnSubmissionCommand ToCommand(this ReturnSubmissionRequest request, Guid submissionId) =>
        new(submissionId, request.DecisionAttemptId!.Value, request.Reason!);

    public static CompleteDistributionCommand ToCommand(this CompleteDistributionRequest request, Guid submissionId) =>
        new(submissionId, request.RecipientId!.Value);
}
