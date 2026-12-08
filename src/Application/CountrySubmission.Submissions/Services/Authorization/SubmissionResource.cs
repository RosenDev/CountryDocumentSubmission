namespace CountrySubmission.Submissions.Services.Authorization;

internal sealed record SubmissionResource(Guid SubmissionId, Guid CountryId, Guid EditorId, Guid? AssignedReviewerId);
