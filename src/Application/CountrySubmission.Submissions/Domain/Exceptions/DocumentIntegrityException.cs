namespace CountrySubmission.Submissions.Domain.Exceptions;

internal sealed class DocumentIntegrityException(Guid snapshotId)
    : Exception($"Snapshot {snapshotId} does not match its recorded SHA-256 hash.");
