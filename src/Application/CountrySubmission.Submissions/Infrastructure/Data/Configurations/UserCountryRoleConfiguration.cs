using CountrySubmission.Submissions.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Submissions.Infrastructure.Data.Configurations;

internal sealed class UserCountryRoleConfiguration : IEntityTypeConfiguration<UserCountryRole>
{
    public void Configure(EntityTypeBuilder<UserCountryRole> builder)
    {
        builder.ToTable("UserCountryRoles", table => table.HasEnumCheck<UserCountryRole, CountryRole>("Role"));
        builder.HasKey(r => new { r.UserId, r.CountryId, r.Role });
        builder.Property(r => r.Role).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Country>().WithMany().HasForeignKey(r => r.CountryId).OnDelete(DeleteBehavior.Restrict);

        // Serves "all Reviewers of a country"; the primary key serves "does this user hold this role".
        builder.HasIndex(r => new { r.CountryId, r.Role });
    }
}
