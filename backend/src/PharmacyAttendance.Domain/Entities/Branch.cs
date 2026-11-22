using PharmacyAttendance.Domain.Common;
using PharmacyAttendance.Domain.Enums;

namespace PharmacyAttendance.Domain.Entities;

public sealed class Branch : AuditableEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
    public string? Address { get; set; }
    public decimal Lat { get; set; }
    public decimal Lng { get; set; }
    public int RadiusM { get; set; } = 100;
    public BranchStatus Status { get; set; } = BranchStatus.Active;
}
