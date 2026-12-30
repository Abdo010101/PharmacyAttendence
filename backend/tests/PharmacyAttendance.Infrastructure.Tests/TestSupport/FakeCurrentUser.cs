using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Infrastructure.Tests.TestSupport;

public sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? UserId { get; init; }
    public Guid? OrganizationId { get; init; }
    public string? Role { get; init; }
    public Guid? DeviceId { get; init; }
    public bool IsAuthenticated => UserId is not null;
}
