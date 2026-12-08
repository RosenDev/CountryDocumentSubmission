using CountrySubmission.Submissions.Contracts.Models;

namespace CountrySubmission.Submissions.Infrastructure.Repositories;

internal sealed record SnapshotContent(DocumentContent Document, string ContentHash);
