using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Domain.Entities;

public sealed class OrganizationSettings : AuditableEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }

    public int MaxFixAccuracyM { get; set; } = 75;
    public int HysteresisM { get; set; } = 20;
    public int ExitGraceMinutes { get; set; } = 3;
    public int AutoCheckoutAfterOutsideMinutes { get; set; } = 90;
    public int MaxSessionHours { get; set; } = 16;
    public bool PermittedExitCountsAsWorked { get; set; } = false;
    public bool NotifyUnpermittedExit { get; set; } = true;
    public bool NotifyCheckIn { get; set; } = false;
    public int MaxExitPermissionMinutes { get; set; } = 240;
    public int RetroRequestHours { get; set; } = 24;
    public int LateToleranceMinutes { get; set; } = 10;
    public int LocationRetentionDays { get; set; } = 90;
    public int AndroidFixIntervalS { get; set; } = 60;
    public TimeOnly? QuietHoursStart { get; set; }
    public TimeOnly? QuietHoursEnd { get; set; }
}
