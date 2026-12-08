namespace CountrySubmission.Submissions.Services.Authorization;

/// <summary>The facts about a submission that authorization depends on.</summary>
internal sealed record SubmissionResource(Guid SubmissionId, Guid CountryId, Guid EditorId, Guid? AssignedReviewerId);
