using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyAttendance.Domain.Entities;

namespace PharmacyAttendance.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.MobileE164).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(500);
        builder.Property(x => x.JobTitle).HasMaxLength(100);
        builder.Property(x => x.InviteCodeHash).HasMaxLength(500);
        builder.Property(x => x.Language).HasMaxLength(10).HasDefaultValue("ar");
        builder.Property(x => x.ConsentVersion).HasMaxLength(50);

        builder.HasIndex(x => x.MobileE164).IsUnique(); // SRS: unique across system
        builder.HasIndex(x => new { x.OrganizationId, x.Status });
    }
}
