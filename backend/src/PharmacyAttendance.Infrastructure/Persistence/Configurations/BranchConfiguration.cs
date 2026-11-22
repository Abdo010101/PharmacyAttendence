using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyAttendance.Domain.Entities;

namespace PharmacyAttendance.Infrastructure.Persistence.Configurations;

public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("branches");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.Lat).HasColumnType("numeric(9,6)");
        builder.Property(x => x.Lng).HasColumnType("numeric(9,6)");
        builder.HasIndex(x => new { x.OrganizationId, x.Status });
    }
}
