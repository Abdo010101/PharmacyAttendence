using PharmacyAttendance.Domain.Common;
using PharmacyAttendance.Domain.Enums;

namespace PharmacyAttendance.Domain.Entities;

public sealed class User : AuditableEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public required string FullName { get; set; }
    public required string MobileE164 { get; set; }
    public string? PasswordHash { get; set; }
    public UserRole Role { get; set; }
    public string? JobTitle { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Invited;
    public string? InviteCodeHash { get; set; }
    public DateTimeOffset? InviteExpiresAt { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public string Language { get; set; } = "ar";
    public string? ConsentVersion { get; set; }
    public DateTimeOffset? ConsentAt { get; set; }

    public ICollection<EmployeeBranch> EmployeeBranches { get; set; } = [];
    public ICollection<Device> Devices { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}
