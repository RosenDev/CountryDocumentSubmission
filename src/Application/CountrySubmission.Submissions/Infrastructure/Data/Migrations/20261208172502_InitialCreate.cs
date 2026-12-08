using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CountrySubmission.Submissions.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    internal partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Countries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Recipients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CountryId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Recipients_Countries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "Countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserCountryRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CountryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserCountryRoles", x => new { x.UserId, x.CountryId, x.Role });
                    table.CheckConstraint("CK_UserCountryRoles_Role", "\"Role\" IN ('Editor', 'Reviewer')");
                    table.ForeignKey(
                        name: "FK_UserCountryRoles_Countries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "Countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserCountryRoles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    PreviousStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    NewStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SnapshotId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecisionAttemptId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Details = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntries", x => x.Id);
                    table.CheckConstraint("CK_AuditEntries_Action", "\"Action\" IN ('SubmissionCreated', 'DocumentUploaded', 'DocumentReplaced', 'ReviewerAssigned', 'ReviewerReassigned', 'SubmittedForReview', 'ResubmittedForReview', 'Approved', 'ReturnedForRevision', 'DistributionCompleted')");
                    table.CheckConstraint("CK_AuditEntries_NewStatus", "\"NewStatus\" IN ('Draft', 'PendingReview', 'ReturnedForRevision', 'Approved', 'Completed')");
                    table.CheckConstraint("CK_AuditEntries_PreviousStatus", "\"PreviousStatus\" IN ('Draft', 'PendingReview', 'ReturnedForRevision', 'Approved', 'Completed')");
                    table.ForeignKey(
                        name: "FK_AuditEntries_Users_ActorId",
                        column: x => x.ActorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DecisionAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    AssignedReviewerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmittedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DecidedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReturnReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DecisionAttempts", x => x.Id);
                    table.UniqueConstraint("AK_DecisionAttempts_SubmissionId_Id", x => new { x.SubmissionId, x.Id });
                    table.CheckConstraint("CK_DecisionAttempts_AttemptNumber", "\"AttemptNumber\" > 0");
                    table.CheckConstraint("CK_DecisionAttempts_DecidedByAssignedReviewer", "\"DecidedBy\" = \"AssignedReviewerId\"");
                    table.CheckConstraint("CK_DecisionAttempts_Outcome", "CASE \"Outcome\"\n    WHEN 'Pending' THEN \"DecidedBy\" IS NULL AND \"DecidedAt\" IS NULL AND \"ReturnReason\" IS NULL\n    WHEN 'Approved' THEN \"DecidedBy\" IS NOT NULL AND \"DecidedAt\" IS NOT NULL AND \"ReturnReason\" IS NULL\n    WHEN 'Returned' THEN \"DecidedBy\" IS NOT NULL AND \"DecidedAt\" IS NOT NULL AND \"ReturnReason\" IS NOT NULL\n    ELSE FALSE\nEND");
                    table.ForeignKey(
                        name: "FK_DecisionAttempts_Users_AssignedReviewerId",
                        column: x => x.AssignedReviewerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DecisionAttempts_Users_DecidedBy",
                        column: x => x.DecidedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DecisionAttempts_Users_SubmittedBy",
                        column: x => x.SubmittedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Distributions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipientId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApprovedSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompletedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Distributions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Distributions_Recipients_RecipientId",
                        column: x => x.RecipientId,
                        principalTable: "Recipients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Distributions_Users_CompletedBy",
                        column: x => x.CompletedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DocumentSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FileSize = table.Column<int>(type: "integer", nullable: false),
                    ContentHash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentSnapshots", x => x.Id);
                    table.UniqueConstraint("AK_DocumentSnapshots_SubmissionId_Id", x => new { x.SubmissionId, x.Id });
                    table.CheckConstraint("CK_DocumentSnapshots_Content", "octet_length(\"Content\") = \"FileSize\" AND \"FileSize\" BETWEEN 1 AND 10485760");
                    table.CheckConstraint("CK_DocumentSnapshots_ContentHash", "\"ContentHash\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("CK_DocumentSnapshots_Version", "\"Version\" > 0");
                    table.ForeignKey(
                        name: "FK_DocumentSnapshots_Users_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Submissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CountryId = table.Column<Guid>(type: "uuid", nullable: false),
                    EditorId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedReviewerId = table.Column<Guid>(type: "uuid", nullable: true),
                    CurrentDecisionAttemptId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedSnapshotId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    AuditEntryCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Submissions", x => x.Id);
                    table.CheckConstraint("CK_Submissions_ApprovedSnapshot", "(\"Status\" IN ('Approved', 'Completed')) = (\"ApprovedSnapshotId\" IS NOT NULL)");
                    table.CheckConstraint("CK_Submissions_CurrentAttempt", "(\"Status\" = 'Draft') = (\"CurrentDecisionAttemptId\" IS NULL)");
                    table.CheckConstraint("CK_Submissions_ReviewerIsNotEditor", "\"AssignedReviewerId\" <> \"EditorId\"");
                    table.CheckConstraint("CK_Submissions_Status", "\"Status\" IN ('Draft', 'PendingReview', 'ReturnedForRevision', 'Approved', 'Completed')");
                    table.ForeignKey(
                        name: "FK_Submissions_Countries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "Countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Submissions_DecisionAttempts_Id_CurrentDecisionAttemptId",
                        columns: x => new { x.Id, x.CurrentDecisionAttemptId },
                        principalTable: "DecisionAttempts",
                        principalColumns: new[] { "SubmissionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Submissions_DocumentSnapshots_Id_ApprovedSnapshotId",
                        columns: x => new { x.Id, x.ApprovedSnapshotId },
                        principalTable: "DocumentSnapshots",
                        principalColumns: new[] { "SubmissionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Submissions_Users_AssignedReviewerId",
                        column: x => x.AssignedReviewerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Submissions_Users_EditorId",
                        column: x => x.EditorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DraftDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FileSize = table.Column<int>(type: "integer", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DraftDocuments", x => x.Id);
                    table.CheckConstraint("CK_DraftDocuments_Content", "octet_length(\"Content\") = \"FileSize\" AND \"FileSize\" BETWEEN 1 AND 10485760");
                    table.ForeignKey(
                        name: "FK_DraftDocuments_Submissions_SubmissionId",
                        column: x => x.SubmissionId,
                        principalTable: "Submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DraftDocuments_Users_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_ActorId",
                table: "AuditEntries",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_SubmissionId_DecisionAttemptId",
                table: "AuditEntries",
                columns: new[] { "SubmissionId", "DecisionAttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_SubmissionId_Sequence",
                table: "AuditEntries",
                columns: new[] { "SubmissionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_SubmissionId_SnapshotId",
                table: "AuditEntries",
                columns: new[] { "SubmissionId", "SnapshotId" });

            migrationBuilder.CreateIndex(
                name: "IX_Countries_Code",
                table: "Countries",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DecisionAttempts_AssignedReviewerId",
                table: "DecisionAttempts",
                column: "AssignedReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_DecisionAttempts_DecidedBy",
                table: "DecisionAttempts",
                column: "DecidedBy");

            migrationBuilder.CreateIndex(
                name: "IX_DecisionAttempts_SnapshotId",
                table: "DecisionAttempts",
                column: "SnapshotId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DecisionAttempts_SubmissionId_AttemptNumber",
                table: "DecisionAttempts",
                columns: new[] { "SubmissionId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DecisionAttempts_SubmissionId_SnapshotId",
                table: "DecisionAttempts",
                columns: new[] { "SubmissionId", "SnapshotId" });

            migrationBuilder.CreateIndex(
                name: "IX_DecisionAttempts_SubmittedBy",
                table: "DecisionAttempts",
                column: "SubmittedBy");

            migrationBuilder.CreateIndex(
                name: "UX_DecisionAttempts_OnePendingPerSubmission",
                table: "DecisionAttempts",
                column: "SubmissionId",
                unique: true,
                filter: "\"Outcome\" = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_Distributions_CompletedBy",
                table: "Distributions",
                column: "CompletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Distributions_RecipientId",
                table: "Distributions",
                column: "RecipientId");

            migrationBuilder.CreateIndex(
                name: "IX_Distributions_SubmissionId",
                table: "Distributions",
                column: "SubmissionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Distributions_SubmissionId_ApprovedSnapshotId",
                table: "Distributions",
                columns: new[] { "SubmissionId", "ApprovedSnapshotId" });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSnapshots_CreatedBy",
                table: "DocumentSnapshots",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentSnapshots_SubmissionId_Version",
                table: "DocumentSnapshots",
                columns: new[] { "SubmissionId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DraftDocuments_SubmissionId",
                table: "DraftDocuments",
                column: "SubmissionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DraftDocuments_UpdatedBy",
                table: "DraftDocuments",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Recipients_CountryId",
                table: "Recipients",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_AssignedReviewerId_Status",
                table: "Submissions",
                columns: new[] { "AssignedReviewerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_CountryId_Status",
                table: "Submissions",
                columns: new[] { "CountryId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_EditorId_Status",
                table: "Submissions",
                columns: new[] { "EditorId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_Id_ApprovedSnapshotId",
                table: "Submissions",
                columns: new[] { "Id", "ApprovedSnapshotId" });

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_Id_CurrentDecisionAttemptId",
                table: "Submissions",
                columns: new[] { "Id", "CurrentDecisionAttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserCountryRoles_CountryId_Role",
                table: "UserCountryRoles",
                columns: new[] { "CountryId", "Role" });

            migrationBuilder.AddForeignKey(
                name: "FK_AuditEntries_DecisionAttempts_SubmissionId_DecisionAttemptId",
                table: "AuditEntries",
                columns: new[] { "SubmissionId", "DecisionAttemptId" },
                principalTable: "DecisionAttempts",
                principalColumns: new[] { "SubmissionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AuditEntries_DocumentSnapshots_SubmissionId_SnapshotId",
                table: "AuditEntries",
                columns: new[] { "SubmissionId", "SnapshotId" },
                principalTable: "DocumentSnapshots",
                principalColumns: new[] { "SubmissionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AuditEntries_Submissions_SubmissionId",
                table: "AuditEntries",
                column: "SubmissionId",
                principalTable: "Submissions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DecisionAttempts_DocumentSnapshots_SubmissionId_SnapshotId",
                table: "DecisionAttempts",
                columns: new[] { "SubmissionId", "SnapshotId" },
                principalTable: "DocumentSnapshots",
                principalColumns: new[] { "SubmissionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DecisionAttempts_Submissions_SubmissionId",
                table: "DecisionAttempts",
                column: "SubmissionId",
                principalTable: "Submissions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Distributions_DocumentSnapshots_SubmissionId_ApprovedSnapsh~",
                table: "Distributions",
                columns: new[] { "SubmissionId", "ApprovedSnapshotId" },
                principalTable: "DocumentSnapshots",
                principalColumns: new[] { "SubmissionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Distributions_Submissions_SubmissionId",
                table: "Distributions",
                column: "SubmissionId",
                principalTable: "Submissions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentSnapshots_Submissions_SubmissionId",
                table: "DocumentSnapshots",
                column: "SubmissionId",
                principalTable: "Submissions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Submissions_DecisionAttempts_Id_CurrentDecisionAttemptId",
                table: "Submissions");

            migrationBuilder.DropForeignKey(
                name: "FK_Submissions_DocumentSnapshots_Id_ApprovedSnapshotId",
                table: "Submissions");

            migrationBuilder.DropTable(
                name: "AuditEntries");

            migrationBuilder.DropTable(
                name: "Distributions");

            migrationBuilder.DropTable(
                name: "DraftDocuments");

            migrationBuilder.DropTable(
                name: "UserCountryRoles");

            migrationBuilder.DropTable(
                name: "Recipients");

            migrationBuilder.DropTable(
                name: "DecisionAttempts");

            migrationBuilder.DropTable(
                name: "DocumentSnapshots");

            migrationBuilder.DropTable(
                name: "Submissions");

            migrationBuilder.DropTable(
                name: "Countries");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
