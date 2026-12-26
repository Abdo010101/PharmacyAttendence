using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyAttendance.Domain.Entities;

namespace PharmacyAttendance.Infrastructure.Persistence.Configurations;

public sealed class EmployeeScheduleEntryConfiguration : IEntityTypeConfiguration<EmployeeScheduleEntry>
{
    public void Configure(EntityTypeBuilder<EmployeeScheduleEntry> builder)
    {
        builder.ToTable("employee_schedule_entries");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.UserId, x.Weekday }).IsUnique();
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        builder.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId);
    }
}
