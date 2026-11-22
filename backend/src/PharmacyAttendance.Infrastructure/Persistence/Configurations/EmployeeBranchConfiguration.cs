using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmacyAttendance.Domain.Entities;

namespace PharmacyAttendance.Infrastructure.Persistence.Configurations;

public sealed class EmployeeBranchConfiguration : IEntityTypeConfiguration<EmployeeBranch>
{
    public void Configure(EntityTypeBuilder<EmployeeBranch> builder)
    {
        builder.ToTable("employee_branches");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.UserId, x.BranchId }).IsUnique();
        builder.HasOne(x => x.User).WithMany(x => x.EmployeeBranches).HasForeignKey(x => x.UserId);
        builder.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId);
    }
}
