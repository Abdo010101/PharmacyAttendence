using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests;

/// <summary>NFR-SEC-003 (RBAC + tenant isolation on every endpoint) and DI-3 (org_id-scoped
/// queries) applied to the Employees feature: a Manager cannot escalate to creating another
/// Manager, and admin actions on a user from a different organization must 404, not leak.</summary>
public sealed class EmployeeRbacAndTenantTests : IDisposable
{
    private readonly SqliteTestDbContextFactory _factory = new();
    private readonly Guid _orgAId;
    private readonly Guid _orgBId;
    private readonly Guid _managerAId;
    private Branch _branchA = null!;
    private User _employeeInOrgB = null!;

    public EmployeeRbacAndTenantTests()
    {
        using var seedDb = _factory.CreateContext();
        var now = DateTimeOffset.UtcNow;

        var orgA = new Organization { Name = "Org A", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        var orgB = new Organization { Name = "Org B", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        seedDb.Organizations.Add(orgA);
        seedDb.Organizations.Add(orgB);
        _orgAId = orgA.Id;
        _orgBId = orgB.Id;

        var managerA = new User
        {
            OrganizationId = _orgAId,
            FullName = "Manager A",
            MobileE164 = "+201000000010",
            Role = UserRole.Manager,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        seedDb.Users.Add(managerA);
        _managerAId = managerA.Id;

        _branchA = new Branch
        {
            OrganizationId = _orgAId,
            Name = "Org A Branch",
            Lat = 30.0m,
            Lng = 31.0m,
            RadiusM = 100,
            Status = BranchStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        seedDb.Branches.Add(_branchA);

        _employeeInOrgB = new User
        {
            OrganizationId = _orgBId,
            FullName = "Employee B",
            MobileE164 = "+201000000020",
            Role = UserRole.Employee,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        seedDb.Users.Add(_employeeInOrgB);
        seedDb.Devices.Add(new Device
        {
            OrganizationId = _orgBId,
            UserId = _employeeInOrgB.Id,
            Platform = "android",
            DeviceFingerprint = "fp-b",
            BoundAt = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        seedDb.SaveChanges();
    }

    [Fact]
    public async Task CreateAsync_ManagerInvitingAnotherManager_IsForbidden()
    {
        _factory.CurrentUser.UserId = _managerAId;
        _factory.CurrentUser.OrganizationId = _orgAId;
        _factory.CurrentUser.Role = nameof(UserRole.Manager);

        await using var db = _factory.CreateContext();
        var sut = new EmployeeService(db, _factory.CurrentUser, new FakePasswordHasher(), new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("Another Manager", "+201000000011", null, "Manager", [_branchA.Id], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task CreateAsync_ManagerInvitingEmployee_Succeeds()
    {
        _factory.CurrentUser.UserId = _managerAId;
        _factory.CurrentUser.OrganizationId = _orgAId;
        _factory.CurrentUser.Role = nameof(UserRole.Manager);

        await using var db = _factory.CreateContext();
        var sut = new EmployeeService(db, _factory.CurrentUser, new FakePasswordHasher(), new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("New Employee", "+201000000012", null, "Employee", [_branchA.Id], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task CreateAsync_WithBranchFromAnotherOrganization_IsRejected()
    {
        _factory.CurrentUser.UserId = _managerAId;
        _factory.CurrentUser.OrganizationId = _orgAId;
        _factory.CurrentUser.Role = nameof(UserRole.Manager);

        await using var db = _factory.CreateContext();
        var foreignBranchId = Guid.NewGuid();
        var sut = new EmployeeService(db, _factory.CurrentUser, new FakePasswordHasher(), new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("New Employee", "+201000000013", null, "Employee", [foreignBranchId], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task ResetDeviceAsync_OnUserFromAnotherOrganization_ReturnsNotFound_AndDoesNotUnbindDevice()
    {
        _factory.CurrentUser.UserId = _managerAId;
        _factory.CurrentUser.OrganizationId = _orgAId;
        _factory.CurrentUser.Role = nameof(UserRole.Manager);

        await using var db = _factory.CreateContext();
        var sut = new EmployeeService(db, _factory.CurrentUser, new FakePasswordHasher(), new FakeDateTimeProvider());

        var result = await sut.ResetDeviceAsync(_employeeInOrgB.Id, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);

        // Confirm the device genuinely was not touched by re-reading without any tenant scope.
        _factory.CurrentUser.OrganizationId = null;
        await using var verifyDb = _factory.CreateContext();
        var device = verifyDb.Devices.Single(d => d.UserId == _employeeInOrgB.Id);
        Assert.Null(device.UnboundAt);
    }

    public void Dispose() => _factory.Dispose();
}
