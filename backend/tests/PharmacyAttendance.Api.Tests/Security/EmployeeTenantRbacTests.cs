using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Security;

/// <summary>
/// NFR-SEC-003 / DI-3 / FR-EMP-001: RBAC and tenant isolation for employee creation.
/// Covers FR-EMP-001 AC2 ("A Manager cannot create another Manager") and the explicit
/// org-scoped branch check in <see cref="EmployeeService"/>, which is a second guard on
/// top of the EF Core tenant query filter (DI-3 says the filter is a safety net, not the
/// only guard).
/// </summary>
public sealed class EmployeeTenantRbacTests
{
    private readonly record struct Seed(Guid OrgAId, Guid OrgABranchId, Guid OrgBBranchId);

    private static async Task<Seed> SeedAsync(SqliteAppDbContextFactory factory)
    {
        using var db = factory.CreateContext();
        var now = DateTimeOffset.UtcNow;

        var orgA = new Organization { Name = "Org A", Timezone = "Africa/Cairo" };
        var orgB = new Organization { Name = "Org B", Timezone = "Africa/Cairo" };
        db.Organizations.AddRange(orgA, orgB);

        var branchA = new Branch
        {
            OrganizationId = orgA.Id,
            Name = "Org A - Branch 1",
            Lat = 30.05m,
            Lng = 31.24m,
            RadiusM = 100,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        var branchB = new Branch
        {
            OrganizationId = orgB.Id,
            Name = "Org B - Branch 1",
            Lat = 30.06m,
            Lng = 31.25m,
            RadiusM = 100,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Branches.AddRange(branchA, branchB);

        await db.SaveChangesAsync();

        return new Seed(orgA.Id, branchA.Id, branchB.Id);
    }

    [Fact]
    public async Task CreateAsync_ManagerInvitingAnotherManager_ReturnsForbidden_FR_EMP_001_AC2()
    {
        using var factory = new SqliteAppDbContextFactory();
        var seed = await SeedAsync(factory);

        var manager = new FakeCurrentUser { UserId = Guid.NewGuid(), OrganizationId = seed.OrgAId, Role = "Manager" };
        using var db = factory.CreateContext(manager);
        var sut = new EmployeeService(db, manager, new Argon2PasswordHasher(), new DateTimeProvider());

        var request = new CreateEmployeeRequest("New Manager", "01000000002", null, "Manager", [seed.OrgABranchId], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task CreateAsync_BranchFromAnotherOrganization_ReturnsNotFound()
    {
        using var factory = new SqliteAppDbContextFactory();
        var seed = await SeedAsync(factory);

        var owner = new FakeCurrentUser { UserId = Guid.NewGuid(), OrganizationId = seed.OrgAId, Role = "Owner" };
        using var db = factory.CreateContext(owner);
        var sut = new EmployeeService(db, owner, new Argon2PasswordHasher(), new DateTimeProvider());

        var request = new CreateEmployeeRequest("Cross Org Employee", "01000000003", null, "Employee", [seed.OrgBBranchId], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task CreateAsync_OwnerInvitingEmployeeToOwnBranch_Succeeds()
    {
        using var factory = new SqliteAppDbContextFactory();
        var seed = await SeedAsync(factory);

        var owner = new FakeCurrentUser { UserId = Guid.NewGuid(), OrganizationId = seed.OrgAId, Role = "Owner" };
        using var db = factory.CreateContext(owner);
        var sut = new EmployeeService(db, owner, new Argon2PasswordHasher(), new DateTimeProvider());

        var request = new CreateEmployeeRequest("Valid Employee", "01000000004", null, "Employee", [seed.OrgABranchId], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);

        using var verifyDb = factory.CreateContext(owner);
        var created = verifyDb.Users.Single(u => u.Id == result.Value!.EmployeeId);
        Assert.Equal(seed.OrgAId, created.OrganizationId);
        Assert.Equal(UserRole.Employee, created.Role);
    }
}
