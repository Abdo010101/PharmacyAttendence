using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Domain.Entities;

public sealed class AuditLog : AuditableEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? ActorUserId { get; set; }
    public required string EntityType { get; set; }
    public Guid EntityId { get; set; }
    public required string Action { get; set; }
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
    public string? Reason { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
