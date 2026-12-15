using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Api.Tests.TestSupport;

/// <summary>Mutable <see cref="ICurrentUser"/> fake so a single AppDbContext can impersonate
/// different users/orgs across assertions, exercising the live tenant query filter.</summary>
public sealed class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
    public Guid? OrganizationId { get; set; }
    public string? Role { get; set; }
    public Guid? DeviceId { get; set; }
    public bool IsAuthenticated => UserId is not null;
}
