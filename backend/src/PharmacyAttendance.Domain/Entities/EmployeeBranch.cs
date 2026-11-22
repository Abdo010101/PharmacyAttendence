using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Domain.Entities;

public sealed class EmployeeBranch : AuditableEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid UserId { get; set; }
    public Guid BranchId { get; set; }
    public bool IsManager { get; set; }

    public User? User { get; set; }
    public Branch? Branch { get; set; }
}
