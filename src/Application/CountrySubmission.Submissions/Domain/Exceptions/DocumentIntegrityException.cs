namespace CountrySubmission.Submissions.Domain.Exceptions;

/// <summary>Stored history no longer matches what was recorded. Never expected; always a server-side fault.</summary>
internal sealed class DocumentIntegrityException(Guid snapshotId)
    : Exception($"Snapshot {snapshotId} does not match its recorded SHA-256 hash.");
