using CountrySubmission.Application.Abstractions;
using CountrySubmission.Application.Common;
using CountrySubmission.Application.Features.Audit;
using CountrySubmission.Application.Features.Documents.Queries;
using CountrySubmission.Application.Features.Submissions;
using CountrySubmission.Application.Features.Submissions.Queries;
using CountrySubmission.Domain.Enums;
using CountrySubmission.Infrastructure.Configurations;
using CountrySubmission.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.Infrastructure.Repositories;

internal sealed class SubmissionReadStore(SubmissionDbContext dbContext) : ISubmissionReadStore
{
    public Task<SubmissionResource?> FindResourceAsync(Guid submissionId, CancellationToken cancellationToken) =>
        dbContext.Submissions
            .Where(s => s.Id == submissionId)
            .Select(s => new SubmissionResource(s.Id, s.CountryId, s.EditorId, s.AssignedReviewerId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<SubmissionSummary>> ListAccessibleAsync(
        Guid userId,
        Guid? countryId,
        SubmissionStatus? status,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        // Same rule as the authorization handler for Read: the right relation plus a role still held in that country.
        var roles = dbContext.UserCountryRoles.Where(r => r.UserId == userId);
        var query = dbContext.Submissions.AsNoTracking().Where(s =>
            (s.EditorId == userId
                && roles.Any(r => r.CountryId == s.CountryId && r.Role == CountryRole.Editor))
            || (s.AssignedReviewerId == userId
                && roles.Any(r => r.CountryId == s.CountryId && r.Role == CountryRole.Reviewer)));

        if (countryId is not null)
        {
            query = query.Where(s => s.CountryId == countryId);
        }

        if (status is not null)
        {
            query = query.Where(s => s.Status == status);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .ThenByDescending(s => s.Id)
            .Skip(page.Offset)
            .Take(page.Size)
            .Select(s => new SubmissionSummary(
                s.Id,
                s.CountryId,
                s.Status,
                s.EditorId,
                s.AssignedReviewerId,
                s.CurrentDecisionAttemptId,
                s.ApprovedSnapshotId,
                s.CreatedAt,
                s.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<SubmissionSummary>(items, page.Number, page.Size, totalCount);
    }

    // One statement, so status, draft and distribution always belong to the same moment.
    public Task<SubmissionReadModel?> FindDetailsAsync(Guid submissionId, CancellationToken cancellationToken) =>
        dbContext.Submissions
            .AsNoTracking()
            .Where(s => s.Id == submissionId)
            .Select(s => new SubmissionReadModel(
                new SubmissionSummary(
                    s.Id,
                    s.CountryId,
                    s.Status,
                    s.EditorId,
                    s.AssignedReviewerId,
                    s.CurrentDecisionAttemptId,
                    s.ApprovedSnapshotId,
                    s.CreatedAt,
                    s.UpdatedAt),
                s.DraftDocument == null
                    ? null
                    : new DraftDocumentDto(
                        s.DraftDocument.FileName,
                        s.DraftDocument.ContentType,
                        s.DraftDocument.FileSize,
                        s.DraftDocument.UpdatedBy,
                        s.DraftDocument.UpdatedAt),
                s.Distribution == null
                    ? null
                    : new DistributionDto(
                        s.Distribution.Id,
                        s.Distribution.RecipientId,
                        dbContext.Recipients.Single(r => r.Id == s.Distribution.RecipientId).DisplayName,
                        s.Distribution.ApprovedSnapshotId,
                        s.Distribution.CompletedBy,
                        s.Distribution.CompletedAt)))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<DecisionAttemptDto>> ListDecisionAttemptsAsync(
        Guid submissionId,
        CancellationToken cancellationToken) =>
        await dbContext.DecisionAttempts
            .AsNoTracking()
            .Where(a => a.SubmissionId == submissionId)
            .OrderBy(a => a.AttemptNumber)
            .Select(a => new DecisionAttemptDto(
                a.Id,
                a.AttemptNumber,
                a.SnapshotId,
                a.AssignedReviewerId,
                a.SubmittedBy,
                a.SubmittedAt,
                a.Outcome,
                a.DecidedBy,
                a.DecidedAt,
                a.ReturnReason))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DocumentSnapshotDto>> ListSnapshotsAsync(
        Guid submissionId,
        CancellationToken cancellationToken) =>
        await (
            from snapshot in dbContext.DocumentSnapshots.AsNoTracking()
            join submission in dbContext.Submissions on snapshot.SubmissionId equals submission.Id
            where snapshot.SubmissionId == submissionId
            orderby snapshot.Version
            select new DocumentSnapshotDto(
                snapshot.Id,
                snapshot.Version,
                snapshot.FileName,
                snapshot.ContentType,
                snapshot.FileSize,
                snapshot.ContentHash,
                submission.ApprovedSnapshotId == snapshot.Id,
                snapshot.CreatedBy,
                snapshot.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<AuditEntryDto>> ListAuditEntriesAsync(
        Guid submissionId,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var entries = dbContext.AuditEntries.AsNoTracking().Where(a => a.SubmissionId == submissionId);

        var totalCount = await entries.CountAsync(cancellationToken);
        var items = await (
            from entry in entries
            join actor in dbContext.Users on entry.ActorId equals actor.Id
            orderby entry.Sequence
            select new AuditEntryDto(
                entry.Id,
                entry.Sequence,
                entry.ActorId,
                actor.DisplayName,
                entry.Action,
                entry.PreviousStatus,
                entry.NewStatus,
                entry.SnapshotId,
                entry.DecisionAttemptId,
                entry.OccurredAt,
                entry.Details))
            .Skip(page.Offset)
            .Take(page.Size)
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditEntryDto>(items, page.Number, page.Size, totalCount);
    }

    public Task<DocumentContent?> FindDraftContentAsync(Guid submissionId, CancellationToken cancellationToken) =>
        dbContext.DraftDocuments
            .Where(d => d.SubmissionId == submissionId)
            .Select(d => new DocumentContent(
                d.FileName,
                d.ContentType,
                EF.Property<byte[]>(d, DocumentColumns.ContentField)))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<SnapshotContent?> FindSnapshotContentAsync(
        Guid submissionId,
        Guid snapshotId,
        CancellationToken cancellationToken) =>
        dbContext.DocumentSnapshots
            .Where(s => s.SubmissionId == submissionId && s.Id == snapshotId)
            .Select(s => new SnapshotContent(
                new DocumentContent(
                    s.FileName,
                    s.ContentType,
                    EF.Property<byte[]>(s, DocumentColumns.ContentField)),
                s.ContentHash))
            .SingleOrDefaultAsync(cancellationToken);
}
