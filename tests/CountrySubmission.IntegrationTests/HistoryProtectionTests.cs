using System.Net;
using CountrySubmission.IntegrationTests.Infrastructure;
using CountrySubmission.Submissions.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CountrySubmission.IntegrationTests;

[Collection(ExclusiveDatabaseCollection.Name)]
public sealed class HistoryProtectionTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData("""UPDATE "DocumentSnapshots" SET "FileName" = 'x.pdf' WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""DELETE FROM "DocumentSnapshots" WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""TRUNCATE "DocumentSnapshots" CASCADE""")]
    [InlineData("""UPDATE "AuditEntries" SET "ActorId" = "ActorId" WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""DELETE FROM "AuditEntries" WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""UPDATE "Distributions" SET "CompletedAt" = now() WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""DELETE FROM "Distributions" WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""UPDATE "DecisionAttempts" SET "DecidedAt" = now() WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""DELETE FROM "DecisionAttempts" WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""UPDATE "Submissions" SET "Status" = 'ReturnedForRevision', "ApprovedSnapshotId" = NULL WHERE "Id" = '{0}'""")]
    public async Task Database_rejects_rewriting_history(string sql)
    {
        var completed = await CompletedAsync();

        await ShouldViolateAsync(PostgresErrorCodes.RestrictViolation, string.Format(sql, completed.Id));
    }

    [Fact]
    public async Task Pending_attempt_cannot_be_redirected_to_another_reviewer()
    {
        var pending = await PendingReviewAsync();

        await ShouldViolateAsync(
            PostgresErrorCodes.RestrictViolation,
            $"""UPDATE "DecisionAttempts" SET "AssignedReviewerId" = '{DemoData.George}' WHERE "SubmissionId" = '{pending.Id}'""");
    }

    [Fact]
    public async Task Submission_cannot_reference_a_snapshot_or_attempt_of_another_submission()
    {
        var target = await PendingReviewAsync();
        var other = await ApprovedAsync();

        await ShouldViolateAsync(
            PostgresErrorCodes.ForeignKeyViolation,
            $"""UPDATE "Submissions" SET "Status" = 'Approved', "ApprovedSnapshotId" = '{other.ApprovedSnapshotId}' WHERE "Id" = '{target.Id}'""");
        await ShouldViolateAsync(
            PostgresErrorCodes.ForeignKeyViolation,
            $"""UPDATE "Submissions" SET "CurrentDecisionAttemptId" = '{other.CurrentDecisionAttemptId}' WHERE "Id" = '{target.Id}'""");
        await ShouldViolateAsync(
            PostgresErrorCodes.ForeignKeyViolation,
            $"""
            INSERT INTO "Distributions" ("Id", "SubmissionId", "RecipientId", "ApprovedSnapshotId", "CompletedBy", "CompletedAt")
            VALUES (gen_random_uuid(), '{target.Id}', '{DemoData.SofiaArchive}', '{other.ApprovedSnapshotId}', '{DemoData.Alice}', now())
            """);
    }

    [Theory]
    [InlineData("""UPDATE "Submissions" SET "Status" = 'Approved' WHERE "Id" = '{0}'""")]
    [InlineData("""UPDATE "Submissions" SET "Status" = 'Draft' WHERE "Id" = '{0}'""")]
    [InlineData("""UPDATE "Submissions" SET "Status" = 'Anything' WHERE "Id" = '{0}'""")]
    [InlineData("""UPDATE "Submissions" SET "AssignedReviewerId" = "EditorId" WHERE "Id" = '{0}'""")]
    [InlineData("""UPDATE "DecisionAttempts" SET "Outcome" = 'Returned' WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""UPDATE "DecisionAttempts" SET "Outcome" = 'Withdrawn', "DecidedBy" = "AssignedReviewerId", "DecidedAt" = now() WHERE "SubmissionId" = '{0}'""")]
    [InlineData("""UPDATE "DecisionAttempts" SET "Outcome" = 'Approved', "DecidedBy" = "SubmittedBy", "DecidedAt" = now() WHERE "SubmissionId" = '{0}'""")]
    public async Task Database_rejects_impossible_states(string sql)
    {
        var pending = await PendingReviewAsync();

        await ShouldViolateAsync(PostgresErrorCodes.CheckViolation, string.Format(sql, pending.Id));
    }

    [Fact]
    public async Task Database_allows_one_pending_attempt_per_submission()
    {
        var pending = await PendingReviewAsync();

        await ShouldViolateAsync(
            PostgresErrorCodes.UniqueViolation,
            $"""
            WITH snapshot AS (
                INSERT INTO "DocumentSnapshots"
                SELECT gen_random_uuid(), "SubmissionId", 2, "FileName", "ContentType", "FileSize", "ContentHash", "CreatedBy", "CreatedAt", "Content"
                FROM "DocumentSnapshots" WHERE "SubmissionId" = '{pending.Id}'
                RETURNING "Id")
            INSERT INTO "DecisionAttempts"
                ("Id", "SubmissionId", "SnapshotId", "AttemptNumber", "AssignedReviewerId", "SubmittedBy", "SubmittedAt", "Outcome")
            SELECT gen_random_uuid(), '{pending.Id}', "Id", 2, '{DemoData.Bob}', '{DemoData.Alice}', now(), 'Pending' FROM snapshot
            """);
    }

    [Fact]
    public async Task Application_refuses_to_save_changed_or_deleted_history()
    {
        var completed = await CompletedAsync();

        await Fixture.QueryDbAsync(async db =>
        {
            var snapshot = await db.DocumentSnapshots.SingleAsync(s => s.SubmissionId == completed.Id);
            db.Entry(snapshot).Property(s => s.FileName).CurrentValue = "changed.pdf";
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
            db.ChangeTracker.Clear();

            db.Remove(await db.AuditEntries.FirstAsync(a => a.SubmissionId == completed.Id));
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            db.ChangeTracker.Clear();

            var attempt = await db.DecisionAttempts.SingleAsync(a => a.SubmissionId == completed.Id);
            db.Entry(attempt).Property(a => a.ReturnReason).CurrentValue = "changed";
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            return true;
        });
    }

    [Fact]
    public async Task Corrupted_snapshot_is_never_handed_out()
    {
        var completed = await CompletedAsync();

        await Fixture.ExecuteSqlAsync($"""
            SET session_replication_role = replica;
            UPDATE "DocumentSnapshots" SET "Content" = overlay("Content" placing '\x00'::bytea from 10)
            WHERE "SubmissionId" = '{completed.Id}';
            RESET session_replication_role;
            """);

        await Alice.DownloadSnapshotAsync(completed.Id, completed.ApprovedSnapshotId!.Value)
            .ShouldFailAsync(HttpStatusCode.InternalServerError, "internal_error");
    }

    private async Task ShouldViolateAsync(string sqlState, string sql) =>
        Assert.Equal(sqlState, (await Assert.ThrowsAsync<PostgresException>(() => Fixture.ExecuteSqlAsync(sql))).SqlState);
}
