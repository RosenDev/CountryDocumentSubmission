using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CountrySubmission.Submissions.Infrastructure.Data.Migrations
{
    internal partial class SharedEditingAndWithdrawal : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Submissions_EditorId_Status",
                table: "Submissions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Submissions_ReviewerIsNotEditor",
                table: "Submissions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DecisionAttempts_DecidedByAssignedReviewer",
                table: "DecisionAttempts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DecisionAttempts_Outcome",
                table: "DecisionAttempts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AuditEntries_Action",
                table: "AuditEntries");

            migrationBuilder.AddColumn<Guid[]>(
                name: "ContributorIds",
                table: "Submissions",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.Sql("""UPDATE "Submissions" SET "ContributorIds" = ARRAY["EditorId"];""");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_EditorId",
                table: "Submissions",
                column: "EditorId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Submissions_ReviewerIsNotContributor",
                table: "Submissions",
                sql: "\"AssignedReviewerId\" <> ALL (\"ContributorIds\")");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DecisionAttempts_DecidedByAssignedReviewer",
                table: "DecisionAttempts",
                sql: "(\"DecidedBy\" = \"AssignedReviewerId\") = (\"Outcome\" <> 'Withdrawn')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DecisionAttempts_Outcome",
                table: "DecisionAttempts",
                sql: "CASE \"Outcome\"\n    WHEN 'Pending' THEN \"DecidedBy\" IS NULL AND \"DecidedAt\" IS NULL AND \"ReturnReason\" IS NULL\n    WHEN 'Approved' THEN \"DecidedBy\" IS NOT NULL AND \"DecidedAt\" IS NOT NULL AND \"ReturnReason\" IS NULL\n    WHEN 'Returned' THEN \"DecidedBy\" IS NOT NULL AND \"DecidedAt\" IS NOT NULL AND \"ReturnReason\" IS NOT NULL\n    WHEN 'Withdrawn' THEN \"DecidedBy\" IS NOT NULL AND \"DecidedAt\" IS NOT NULL AND \"ReturnReason\" IS NULL\n    ELSE FALSE\nEND");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AuditEntries_Action",
                table: "AuditEntries",
                sql: "\"Action\" IN ('SubmissionCreated', 'DocumentUploaded', 'DocumentReplaced', 'ReviewerAssigned', 'ReviewerReassigned', 'SubmittedForReview', 'ResubmittedForReview', 'Approved', 'ReturnedForRevision', 'WithdrawnFromReview', 'DistributionCompleted')");
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Submissions_EditorId",
                table: "Submissions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Submissions_ReviewerIsNotContributor",
                table: "Submissions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DecisionAttempts_DecidedByAssignedReviewer",
                table: "DecisionAttempts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DecisionAttempts_Outcome",
                table: "DecisionAttempts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AuditEntries_Action",
                table: "AuditEntries");

            migrationBuilder.DropColumn(
                name: "ContributorIds",
                table: "Submissions");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_EditorId_Status",
                table: "Submissions",
                columns: new[] { "EditorId", "Status" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Submissions_ReviewerIsNotEditor",
                table: "Submissions",
                sql: "\"AssignedReviewerId\" <> \"EditorId\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DecisionAttempts_DecidedByAssignedReviewer",
                table: "DecisionAttempts",
                sql: "\"DecidedBy\" = \"AssignedReviewerId\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DecisionAttempts_Outcome",
                table: "DecisionAttempts",
                sql: "CASE \"Outcome\"\n    WHEN 'Pending' THEN \"DecidedBy\" IS NULL AND \"DecidedAt\" IS NULL AND \"ReturnReason\" IS NULL\n    WHEN 'Approved' THEN \"DecidedBy\" IS NOT NULL AND \"DecidedAt\" IS NOT NULL AND \"ReturnReason\" IS NULL\n    WHEN 'Returned' THEN \"DecidedBy\" IS NOT NULL AND \"DecidedAt\" IS NOT NULL AND \"ReturnReason\" IS NOT NULL\n    ELSE FALSE\nEND");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AuditEntries_Action",
                table: "AuditEntries",
                sql: "\"Action\" IN ('SubmissionCreated', 'DocumentUploaded', 'DocumentReplaced', 'ReviewerAssigned', 'ReviewerReassigned', 'SubmittedForReview', 'ResubmittedForReview', 'Approved', 'ReturnedForRevision', 'DistributionCompleted')");
        }
    }
}
