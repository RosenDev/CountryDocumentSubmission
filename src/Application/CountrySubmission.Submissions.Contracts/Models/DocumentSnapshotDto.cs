namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record DocumentSnapshotDto(
    Guid Id,
    int Version,
    string FileName,
    string ContentType,
    int FileSize,
    string ContentHash,
    bool IsApproved,
    Guid CreatedBy,
    DateTimeOffset CreatedAt);
