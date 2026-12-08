namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record DistributionDto(
    Guid Id,
    Guid RecipientId,
    string RecipientName,
    Guid ApprovedSnapshotId,
    Guid CompletedBy,
    DateTimeOffset CompletedAt);
