using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Submissions.Infrastructure.Data.Configurations;

internal sealed class DecisionAttemptConfiguration : IEntityTypeConfiguration<DecisionAttempt>
{
    public void Configure(EntityTypeBuilder<DecisionAttempt> builder)
    {
        builder.ToTable("DecisionAttempts", table =>
        {
            table.HasCheckConstraint("CK_DecisionAttempts_AttemptNumber", "\"AttemptNumber\" > 0");

            // Doubles as the list of valid outcomes: anything else matches no branch.
            table.HasCheckConstraint(
                "CK_DecisionAttempts_Outcome",
                """
                CASE "Outcome"
                    WHEN 'Pending' THEN "DecidedBy" IS NULL AND "DecidedAt" IS NULL AND "ReturnReason" IS NULL
                    WHEN 'Approved' THEN "DecidedBy" IS NOT NULL AND "DecidedAt" IS NOT NULL AND "ReturnReason" IS NULL
                    WHEN 'Returned' THEN "DecidedBy" IS NOT NULL AND "DecidedAt" IS NOT NULL AND "ReturnReason" IS NOT NULL
                    ELSE FALSE
                END
                """);

            table.HasCheckConstraint(
                "CK_DecisionAttempts_DecidedByAssignedReviewer",
                "\"DecidedBy\" = \"AssignedReviewerId\"");
        });

        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Outcome).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.ReturnReason).HasMaxLength(DecisionAttempt.MaxReturnReasonLength);

        // Composite: the reviewed snapshot must belong to the same submission as the attempt.
        builder.HasOne<DocumentSnapshot>()
            .WithMany()
            .HasForeignKey(a => new { a.SubmissionId, a.SnapshotId })
            .HasPrincipalKey(s => new { s.SubmissionId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>().WithMany().HasForeignKey(a => a.AssignedReviewerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(a => a.SubmittedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(a => a.DecidedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.SubmissionId, a.AttemptNumber }).IsUnique();
        builder.HasIndex(a => a.SnapshotId).IsUnique();

        builder.HasIndex(a => a.SubmissionId, "UX_DecisionAttempts_OnePendingPerSubmission")
            .IsUnique()
            .HasFilter($"\"Outcome\" = '{nameof(DecisionOutcome.Pending)}'");
    }
}
