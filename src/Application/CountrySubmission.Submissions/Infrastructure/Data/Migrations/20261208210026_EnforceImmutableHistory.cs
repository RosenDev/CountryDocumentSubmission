using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CountrySubmission.Submissions.Infrastructure.Data.Migrations
{
    internal partial class EnforceImmutableHistory : Migration
    {
        private static readonly string[] AppendOnlyTables = ["DocumentSnapshots", "AuditEntries", "Distributions"];

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE FUNCTION submissions.reject_history_change() RETURNS trigger LANGUAGE plpgsql AS $$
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
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON submissions."{table}"
                    FOR EACH STATEMENT EXECUTE FUNCTION submissions.reject_history_change();
                    """);
            }

            migrationBuilder.Sql("""
                CREATE TRIGGER "TR_DecisionAttempts_NoDelete"
                BEFORE DELETE OR TRUNCATE ON submissions."DecisionAttempts"
                FOR EACH STATEMENT EXECUTE FUNCTION submissions.reject_history_change();

                CREATE TRIGGER "TR_DecisionAttempts_DecideOnce"
                BEFORE UPDATE ON submissions."DecisionAttempts"
                FOR EACH ROW
                WHEN (OLD."Outcome" <> 'Pending'
                    OR (OLD."Id", OLD."SubmissionId", OLD."SnapshotId", OLD."AttemptNumber",
                        OLD."AssignedReviewerId", OLD."SubmittedBy", OLD."SubmittedAt")
                    IS DISTINCT FROM
                       (NEW."Id", NEW."SubmissionId", NEW."SnapshotId", NEW."AttemptNumber",
                        NEW."AssignedReviewerId", NEW."SubmittedBy", NEW."SubmittedAt"))
                EXECUTE FUNCTION submissions.reject_history_change();
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER "TR_Submissions_KeepApprovedSnapshot"
                BEFORE UPDATE ON submissions."Submissions"
                FOR EACH ROW
                WHEN (OLD."ApprovedSnapshotId" IS NOT NULL
                    AND NEW."ApprovedSnapshotId" IS DISTINCT FROM OLD."ApprovedSnapshotId")
                EXECUTE FUNCTION submissions.reject_history_change();
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION submissions.reject_history_change() CASCADE;");
        }
    }
}
