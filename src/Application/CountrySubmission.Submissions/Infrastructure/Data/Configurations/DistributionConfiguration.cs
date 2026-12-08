using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Submissions.Infrastructure.Data.Configurations;

/// <summary>The one-to-one relationship in <see cref="SubmissionConfiguration"/> makes SubmissionId unique.</summary>
internal sealed class DistributionConfiguration : IEntityTypeConfiguration<Distribution>
{
    public void Configure(EntityTypeBuilder<Distribution> builder)
    {
        builder.ToTable("Distributions");
        builder.Property(d => d.Id).ValueGeneratedNever();

        builder.HasOne<Recipient>().WithMany().HasForeignKey(d => d.RecipientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(d => d.CompletedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<DocumentSnapshot>()
            .WithMany()
            .HasForeignKey(d => new { d.SubmissionId, d.ApprovedSnapshotId })
            .HasPrincipalKey(s => new { s.SubmissionId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
