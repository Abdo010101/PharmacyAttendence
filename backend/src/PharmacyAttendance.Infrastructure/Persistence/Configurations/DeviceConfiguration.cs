using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyAttendance.Domain.Entities;

namespace PharmacyAttendance.Infrastructure.Persistence.Configurations;

public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Platform).HasMaxLength(20).IsRequired();
        builder.Property(x => x.DeviceFingerprint).HasMaxLength(200);
        builder.Property(x => x.PushToken).HasMaxLength(1000);
        builder.Property(x => x.AppVersion).HasMaxLength(50);
        builder.Property(x => x.OsVersion).HasMaxLength(50);

        builder.HasIndex(x => x.UserId)
            .HasFilter("\"UnboundAt\" IS NULL")
            .IsUnique(); // one active device per user
    }
}
