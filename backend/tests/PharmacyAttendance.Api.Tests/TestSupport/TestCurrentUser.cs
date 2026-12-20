using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Api.Tests.TestSupport;

public sealed class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
    public Guid? OrganizationId { get; set; }
    public string? Role { get; set; }
    public Guid? DeviceId { get; set; }
    public bool IsAuthenticated => UserId is not null;
}
