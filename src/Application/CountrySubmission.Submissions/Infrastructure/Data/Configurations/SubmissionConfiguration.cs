using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Submissions.Infrastructure.Data.Configurations;

internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.ToTable("Submissions", table =>
        {
            table.HasEnumCheck<Submission, SubmissionStatus>("Status");

            table.HasCheckConstraint(
                "CK_Submissions_ReviewerIsNotEditor",
                "\"AssignedReviewerId\" <> \"EditorId\"");

            table.HasCheckConstraint(
                "CK_Submissions_ApprovedSnapshot",
                """("Status" IN ('Approved', 'Completed')) = ("ApprovedSnapshotId" IS NOT NULL)""");

            table.HasCheckConstraint(
                "CK_Submissions_CurrentAttempt",
                """("Status" = 'Draft') = ("CurrentDecisionAttemptId" IS NULL)""");
        });

        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(s => s.ConcurrencyToken).IsConcurrencyToken();

        builder.HasOne<Country>().WithMany().HasForeignKey(s => s.CountryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.EditorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.AssignedReviewerId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.DraftDocument)
            .WithOne()
            .HasForeignKey<DraftDocument>(d => d.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Distribution)
            .WithOne()
            .HasForeignKey<Distribution>(d => d.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Snapshots)
            .WithOne()
            .HasForeignKey(s => s.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.DecisionAttempts)
            .WithOne()
            .HasForeignKey(a => a.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.AuditEntries)
            .WithOne()
            .HasForeignKey(a => a.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Composite keys: these references can only point at rows that belong to this very submission.
        builder.HasOne<DecisionAttempt>()
            .WithMany()
            .HasForeignKey(s => new { s.Id, s.CurrentDecisionAttemptId })
            .HasPrincipalKey(a => new { a.SubmissionId, a.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<DocumentSnapshot>()
            .WithMany()
            .HasForeignKey(s => new { s.Id, s.ApprovedSnapshotId })
            .HasPrincipalKey(s => new { s.SubmissionId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // List queries: "my submissions" as Editor or Reviewer, and by country, each optionally by status.
        builder.HasIndex(s => new { s.EditorId, s.Status });
        builder.HasIndex(s => new { s.AssignedReviewerId, s.Status });
        builder.HasIndex(s => new { s.CountryId, s.Status });
    }
}
