using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Infrastructure.Services;
using PharmacyAttendance.Infrastructure.Tests.TestSupport;

namespace PharmacyAttendance.Infrastructure.Tests;

/// <summary>
/// FR-EMP-001 (add employee, Manager limited to their branches) and NFR-SEC-003/DI-3
/// (RBAC + tenant isolation on every endpoint). Exercised against EmployeeService directly
/// with a Sqlite in-memory AppDbContext so the tenant query filter and role checks run
/// through real EF Core, without a live Postgres instance.
/// </summary>
public sealed class EmployeeServiceRbacAndTenantIsolationTests
{
    [Fact]
    public async Task CreateAsync_ManagerCreatingAnotherManager_ReturnsForbidden()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var (orgA, _, branchA, _) = await TestDataSeeder.SeedTwoOrgsWithBranchesAsync(fixture);

        var managerA = new FakeCurrentUser { OrganizationId = orgA.Id, UserId = Guid.NewGuid(), Role = "Manager" };
        using var db = fixture.CreateContext(managerA);
        var sut = new EmployeeService(db, managerA, new Argon2PasswordHasher(), new DateTimeProvider());

        var request = new CreateEmployeeRequest("New Manager", "01000000001", null, "Manager", [branchA.Id], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task CreateAsync_OwnerCreatingManager_Succeeds()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var (orgA, _, branchA, _) = await TestDataSeeder.SeedTwoOrgsWithBranchesAsync(fixture);

        var ownerA = new FakeCurrentUser { OrganizationId = orgA.Id, UserId = Guid.NewGuid(), Role = "Owner" };
        using var db = fixture.CreateContext(ownerA);
        var sut = new EmployeeService(db, ownerA, new Argon2PasswordHasher(), new DateTimeProvider());

        var request = new CreateEmployeeRequest("New Manager", "01000000002", null, "Manager", [branchA.Id], [branchA.Id]);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(6, result.Value!.InviteCode.Length);
    }

    [Fact]
    public async Task CreateAsync_WithBranchFromAnotherOrganization_ReturnsNotFound()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var (orgA, _, _, branchB) = await TestDataSeeder.SeedTwoOrgsWithBranchesAsync(fixture);

        var ownerA = new FakeCurrentUser { OrganizationId = orgA.Id, UserId = Guid.NewGuid(), Role = "Owner" };
        using var db = fixture.CreateContext(ownerA);
        var sut = new EmployeeService(db, ownerA, new Argon2PasswordHasher(), new DateTimeProvider());

        // branchB belongs to org B; org A must not be able to assign an employee to it.
        var request = new CreateEmployeeRequest("Cross Tenant Hire", "01000000003", null, "Employee", [branchB.Id], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task ResetDeviceAsync_EmployeeFromAnotherOrganization_ReturnsNotFound()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var (orgA, orgB, _, _) = await TestDataSeeder.SeedTwoOrgsWithBranchesAsync(fixture);
        var employeeOfOrgB = await TestDataSeeder.SeedEmployeeAsync(fixture, orgB.Id, "01000000004");
        await TestDataSeeder.SeedActiveDeviceAsync(fixture, orgB.Id, employeeOfOrgB.Id);

        var managerA = new FakeCurrentUser { OrganizationId = orgA.Id, UserId = Guid.NewGuid(), Role = "Manager" };
        using var db = fixture.CreateContext(managerA);
        var sut = new EmployeeService(db, managerA, new Argon2PasswordHasher(), new DateTimeProvider());

        var result = await sut.ResetDeviceAsync(employeeOfOrgB.Id, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task ResetDeviceAsync_EmployeeFromOwnOrganization_UnbindsActiveDevice()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var (orgA, _, _, _) = await TestDataSeeder.SeedTwoOrgsWithBranchesAsync(fixture);
        var employeeOfOrgA = await TestDataSeeder.SeedEmployeeAsync(fixture, orgA.Id, "01000000005");
        await TestDataSeeder.SeedActiveDeviceAsync(fixture, orgA.Id, employeeOfOrgA.Id);

        var managerA = new FakeCurrentUser { OrganizationId = orgA.Id, UserId = Guid.NewGuid(), Role = "Manager" };
        using var db = fixture.CreateContext(managerA);
        var sut = new EmployeeService(db, managerA, new Argon2PasswordHasher(), new DateTimeProvider());

        var result = await sut.ResetDeviceAsync(employeeOfOrgA.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);

        using var verifyDb = fixture.CreateContext();
        var device = Assert.Single(verifyDb.Devices.Where(d => d.UserId == employeeOfOrgA.Id));
        Assert.NotNull(device.UnboundAt);
    }

    [Fact]
    public async Task CreateAsync_WithoutOrganizationContext_ReturnsForbidden()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var unauthenticated = new FakeCurrentUser();
        using var db = fixture.CreateContext(unauthenticated);
        var sut = new EmployeeService(db, unauthenticated, new Argon2PasswordHasher(), new DateTimeProvider());

        var request = new CreateEmployeeRequest("Nobody", "01000000006", null, "Employee", [Guid.NewGuid()], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }
}
