using PharmacyAttendance.Domain.Common;
using PharmacyAttendance.Domain.Enums;

namespace PharmacyAttendance.Domain.Entities;

// FR-EMP-004: one row per weekday per employee. A shift may end after midnight
// (ShiftEnd < ShiftStart means the shift spans into the next day) — consumed later
// by BR-20/BR-21 late/early calculations, not interpreted here.
public sealed class EmployeeScheduleEntry : AuditableEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid UserId { get; set; }
    public Weekday Weekday { get; set; }
    public bool IsDayOff { get; set; }
    public TimeOnly? ShiftStart { get; set; }
    public TimeOnly? ShiftEnd { get; set; }
    public Guid? BranchId { get; set; }

    public User? User { get; set; }
    public Branch? Branch { get; set; }
}
