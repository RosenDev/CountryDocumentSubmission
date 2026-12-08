using CountrySubmission.Submissions.Contracts.Models;

namespace CountrySubmission.Submissions.Infrastructure.Repositories;

internal sealed record SubmissionReadModel(
    SubmissionDto Submission,
    DraftDocumentDto? DraftDocument,
    DistributionDto? Distribution);
