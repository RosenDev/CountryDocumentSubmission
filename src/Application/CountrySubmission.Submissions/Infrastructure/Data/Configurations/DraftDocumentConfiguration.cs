using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Submissions.Infrastructure.Data.Configurations;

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
