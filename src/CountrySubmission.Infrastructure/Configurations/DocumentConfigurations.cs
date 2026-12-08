using CountrySubmission.Domain.Entities;
using CountrySubmission.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Infrastructure.Configurations;

internal static class DocumentColumns
{
    /// <summary>Private field that holds the bytes, so the entities never expose a mutable array.</summary>
    public const string ContentField = "_content";

    public const int MaxContentTypeLength = 100;

    public static readonly string ContentCheck =
        $"""octet_length("Content") = "FileSize" AND "FileSize" BETWEEN 1 AND {DocumentFile.MaxSizeInBytes}""";
}

internal sealed class DraftDocumentConfiguration : IEntityTypeConfiguration<DraftDocument>
{
    public void Configure(EntityTypeBuilder<DraftDocument> builder)
    {
        builder.ToTable(
            "DraftDocuments",
            table => table.HasCheckConstraint("CK_DraftDocuments_Content", DocumentColumns.ContentCheck));

        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.FileName).HasMaxLength(DocumentFile.MaxFileNameLength);
        builder.Property(d => d.ContentType).HasMaxLength(DocumentColumns.MaxContentTypeLength);
        builder.Property<byte[]>(DocumentColumns.ContentField).HasColumnName("Content").IsRequired();
        builder.HasOne<User>().WithMany().HasForeignKey(d => d.UpdatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class DocumentSnapshotConfiguration : IEntityTypeConfiguration<DocumentSnapshot>
{
    public void Configure(EntityTypeBuilder<DocumentSnapshot> builder)
    {
        builder.ToTable("DocumentSnapshots", table =>
        {
            table.HasCheckConstraint("CK_DocumentSnapshots_Content", DocumentColumns.ContentCheck);
            table.HasCheckConstraint("CK_DocumentSnapshots_Version", """ "Version" > 0 """.Trim());
            table.HasCheckConstraint("CK_DocumentSnapshots_ContentHash", """ "ContentHash" ~ '^[0-9a-f]{64}$' """.Trim());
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
