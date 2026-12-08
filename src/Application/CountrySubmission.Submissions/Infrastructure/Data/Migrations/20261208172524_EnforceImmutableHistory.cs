using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CountrySubmission.Submissions.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Second line of defence for document and workflow history. These triggers also stop changes that bypass the
    /// application, such as a manual UPDATE. A database owner can still disable them, so production access should
    /// use a less privileged role.
    /// </summary>
    internal partial class EnforceImmutableHistory : Migration
    {
        private static readonly string[] AppendOnlyTables = ["DocumentSnapshots", "AuditEntries", "Distributions"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE FUNCTION reject_history_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION '% is append-only: % is not allowed', TG_TABLE_NAME, TG_OP
                        USING ERRCODE = 'restrict_violation';
                END;
                $$;
                """);

            foreach (var table in AppendOnlyTables)
            {
                migrationBuilder.Sql($"""
                    CREATE TRIGGER "TR_{table}_AppendOnly"
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON "{table}"
                    FOR EACH STATEMENT EXECUTE FUNCTION reject_history_change();
                    """);
            }

            // An attempt is updated exactly once, when it is decided. What was submitted, and to whom, never changes.
            migrationBuilder.Sql("""
                CREATE TRIGGER "TR_DecisionAttempts_NoDelete"
                BEFORE DELETE OR TRUNCATE ON "DecisionAttempts"
                FOR EACH STATEMENT EXECUTE FUNCTION reject_history_change();

                CREATE TRIGGER "TR_DecisionAttempts_DecideOnce"
                BEFORE UPDATE ON "DecisionAttempts"
                FOR EACH ROW
                WHEN (OLD."Outcome" <> 'Pending'
                    OR (OLD."Id", OLD."SubmissionId", OLD."SnapshotId", OLD."AttemptNumber",
                        OLD."AssignedReviewerId", OLD."SubmittedBy", OLD."SubmittedAt")
                    IS DISTINCT FROM
                       (NEW."Id", NEW."SubmissionId", NEW."SnapshotId", NEW."AttemptNumber",
                        NEW."AssignedReviewerId", NEW."SubmittedBy", NEW."SubmittedAt"))
                EXECUTE FUNCTION reject_history_change();
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "TR_Submissions_KeepApprovedSnapshot"
                BEFORE UPDATE ON "Submissions"
                FOR EACH ROW
                WHEN (OLD."ApprovedSnapshotId" IS NOT NULL
                    AND NEW."ApprovedSnapshotId" IS DISTINCT FROM OLD."ApprovedSnapshotId")
                EXECUTE FUNCTION reject_history_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Dropping the function with CASCADE also drops every trigger that uses it.
            migrationBuilder.Sql("DROP FUNCTION reject_history_change() CASCADE;");
        }
    }
}
