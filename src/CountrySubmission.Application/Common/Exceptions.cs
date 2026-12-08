namespace CountrySubmission.Application.Common;

/// <summary>The resource does not exist, or the user must not learn that it does.</summary>
public sealed class ResourceNotFoundException(string resourceName) : Exception($"{resourceName} was not found.");

public sealed class AccessDeniedException() : Exception("You do not have permission to perform this action.");

/// <summary>The submission changed between being read and being saved. Nothing was committed.</summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("The submission was changed by another request. Reload it and try again.", innerException);

/// <summary>Stored history no longer matches what was recorded. Never expected; always a server-side fault.</summary>
public sealed class DocumentIntegrityException(Guid snapshotId)
    : Exception($"Snapshot {snapshotId} does not match its recorded SHA-256 hash.");
