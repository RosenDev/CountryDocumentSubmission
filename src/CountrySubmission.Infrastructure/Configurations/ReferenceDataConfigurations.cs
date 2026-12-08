using CountrySubmission.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Infrastructure.Configurations;

internal sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.ToTable("Countries");
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Code).HasMaxLength(2).IsFixedLength();
        builder.Property(c => c.Name).HasMaxLength(100);
        builder.HasIndex(c => c.Code).IsUnique();
    }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.Property(u => u.Id).ValueGeneratedNever();
        builder.Property(u => u.DisplayName).HasMaxLength(200);
    }
}

internal sealed class UserCountryRoleConfiguration : IEntityTypeConfiguration<UserCountryRole>
{
    public void Configure(EntityTypeBuilder<UserCountryRole> builder)
    {
        builder.ToTable("UserCountryRoles", table => table.HasEnumCheck<UserCountryRole, Domain.Enums.CountryRole>("Role"));
        builder.HasKey(r => new { r.UserId, r.CountryId, r.Role });
        builder.Property(r => r.Role).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Country>().WithMany().HasForeignKey(r => r.CountryId).OnDelete(DeleteBehavior.Restrict);

        // Serves "all Reviewers of a country"; the primary key serves "does this user hold this role".
        builder.HasIndex(r => new { r.CountryId, r.Role });
    }
}

internal sealed class RecipientConfiguration : IEntityTypeConfiguration<Recipient>
{
    public void Configure(EntityTypeBuilder<Recipient> builder)
    {
        builder.ToTable("Recipients");
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.DisplayName).HasMaxLength(200);
        builder.HasOne<Country>().WithMany().HasForeignKey(r => r.CountryId).OnDelete(DeleteBehavior.Restrict);
    }
}
