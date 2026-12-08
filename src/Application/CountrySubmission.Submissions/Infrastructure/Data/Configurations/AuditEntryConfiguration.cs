using System.Text.Json;
using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Submissions.Infrastructure.Data.Configurations;

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries", table =>
        {
            table.HasEnumCheck<AuditEntry, AuditAction>("Action");
            table.HasEnumCheck<AuditEntry, SubmissionStatus>("PreviousStatus");
            table.HasEnumCheck<AuditEntry, SubmissionStatus>("NewStatus");
        });

        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Action).HasConversion<string>().HasMaxLength(30);
        builder.Property(a => a.PreviousStatus).HasConversion<string>().HasMaxLength(30);
        builder.Property(a => a.NewStatus).HasConversion<string>().HasMaxLength(30);

        builder.Property(a => a.Details)
            .HasColumnType("jsonb")
            .HasConversion(
                details => JsonSerializer.Serialize(details, JsonSerializerOptions.Default),
                json => JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonSerializerOptions.Default)!,
                // Entries are never modified after insertion, so comparing references is enough.
                new ValueComparer<IReadOnlyDictionary<string, string>>(
                    (left, right) => ReferenceEquals(left, right),
                    details => details.GetHashCode()));

        builder.HasOne<User>().WithMany().HasForeignKey(a => a.ActorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<DocumentSnapshot>()
            .WithMany()
            .HasForeignKey(a => new { a.SubmissionId, a.SnapshotId })
            .HasPrincipalKey(s => new { s.SubmissionId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<DecisionAttempt>()
            .WithMany()
            .HasForeignKey(a => new { a.SubmissionId, a.DecisionAttemptId })
            .HasPrincipalKey(a => new { a.SubmissionId, a.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // History is read in this order, so no separate index on OccurredAt is needed.
        builder.HasIndex(a => new { a.SubmissionId, a.Sequence }).IsUnique();
    }
}
