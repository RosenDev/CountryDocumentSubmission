using CountrySubmission.Submissions.Contracts.Models;

namespace CountrySubmission.Submissions.Infrastructure.Repositories;

/// <summary>What the read repository returns about a submission, before it is tailored to the current user.</summary>
internal sealed record SubmissionReadModel(
    SubmissionDto Submission,
    DraftDocumentDto? DraftDocument,
    DistributionDto? Distribution);
