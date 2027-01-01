using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Infrastructure.Tests;

public sealed class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
    public Guid? OrganizationId { get; set; }
    public string? Role { get; set; }
    public Guid? DeviceId { get; set; }
    public bool IsAuthenticated => OrganizationId is not null;
}
