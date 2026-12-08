using CountrySubmission.Submissions.Contracts.Models;

namespace CountrySubmission.Submissions.Infrastructure.Repositories;

/// <summary>A stored snapshot with the hash recorded when it was submitted.</summary>
internal sealed record SnapshotContent(DocumentContent Document, string ContentHash);
