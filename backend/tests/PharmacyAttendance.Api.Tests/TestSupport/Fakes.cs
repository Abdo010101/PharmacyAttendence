using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Api.Tests.TestSupport;

public sealed class FakeDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hashed:{password}";
    public bool Verify(string password, string passwordHash) => passwordHash == $"hashed:{password}";
}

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
