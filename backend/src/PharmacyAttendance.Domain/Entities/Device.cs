using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Domain.Entities;

public sealed class Device : AuditableEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid UserId { get; set; }
    public required string Platform { get; set; } // android/ios
    public string? DeviceFingerprint { get; set; }
    public string? PushToken { get; set; }
    public string? AppVersion { get; set; }
    public string? OsVersion { get; set; }
    public DateTimeOffset BoundAt { get; set; }
    public DateTimeOffset? UnboundAt { get; set; }

    public User? User { get; set; }
}
