namespace CountrySubmission.Submissions.Contracts.Models;

public sealed record DraftDocumentDto(
    string FileName,
    string ContentType,
    int FileSize,
    Guid UpdatedBy,
    DateTimeOffset UpdatedAt);
