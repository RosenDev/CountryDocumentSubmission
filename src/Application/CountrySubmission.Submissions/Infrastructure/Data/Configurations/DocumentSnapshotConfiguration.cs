using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Submissions.Infrastructure.Data.Configurations;

internal sealed class DocumentSnapshotConfiguration : IEntityTypeConfiguration<DocumentSnapshot>
{
    public void Configure(EntityTypeBuilder<DocumentSnapshot> builder)
    {
        builder.ToTable("DocumentSnapshots", table =>
        {
            table.HasCheckConstraint("CK_DocumentSnapshots_Content", DocumentColumns.ContentCheck);
            table.HasCheckConstraint("CK_DocumentSnapshots_Version", "\"Version\" > 0");
            table.HasCheckConstraint("CK_DocumentSnapshots_ContentHash", "\"ContentHash\" ~ '^[0-9a-f]{64}$'");
        });

        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.FileName).HasMaxLength(DocumentFile.MaxFileNameLength);
        builder.Property(s => s.ContentType).HasMaxLength(DocumentColumns.MaxContentTypeLength);
        builder.Property(s => s.ContentHash).HasMaxLength(64).IsFixedLength();
        builder.Property<byte[]>(DocumentColumns.ContentField).HasColumnName("Content").IsRequired();
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.CreatedBy).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => new { s.SubmissionId, s.Version }).IsUnique();
    }
}
