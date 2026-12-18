using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Security;

/// <summary>
/// NFR-SEC-003 / DI-3: every query must be scoped by organization_id, and a user from one
/// org must never be able to read another org's resources. These tests exercise
/// <see cref="BranchService"/> against a seeded SQLite in-memory database so the EF Core
/// tenant query filter and the service logic are both covered without a live PostgreSQL instance.
/// </summary>
public sealed class BranchTenantIsolationTests
{
    private readonly record struct Seed(Guid OrgAId, Guid OrgAOwnerId, Guid OrgABranchId, Guid OrgBBranchId);

    private static async Task<Seed> SeedAsync(SqliteAppDbContextFactory factory)
    {
        using var db = factory.CreateContext();
        var now = DateTimeOffset.UtcNow;

        var orgA = new Organization { Name = "Org A", Timezone = "Africa/Cairo" };
        var orgB = new Organization { Name = "Org B", Timezone = "Africa/Cairo" };
        db.Organizations.AddRange(orgA, orgB);

        var ownerA = new User
        {
            OrganizationId = orgA.Id,
            FullName = "Owner A",
            MobileE164 = "+201000000001",
            Role = UserRole.Owner,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Users.Add(ownerA);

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

        return new Seed(orgA.Id, ownerA.Id, branchA.Id, branchB.Id);
    }

    [Fact]
    public async Task GetByIdAsync_BranchFromAnotherOrg_ReturnsNotFound_TC_SEC_01()
    {
        using var factory = new SqliteAppDbContextFactory();
        var seed = await SeedAsync(factory);

        var ownerA = new FakeCurrentUser { UserId = seed.OrgAOwnerId, OrganizationId = seed.OrgAId, Role = "Owner" };
        using var db = factory.CreateContext(ownerA);
        var sut = new BranchService(db, ownerA, new DateTimeProvider());

        var result = await sut.GetByIdAsync(seed.OrgBBranchId, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task GetByIdAsync_BranchFromOwnOrg_ReturnsBranch()
    {
        using var factory = new SqliteAppDbContextFactory();
        var seed = await SeedAsync(factory);

        var ownerA = new FakeCurrentUser { UserId = seed.OrgAOwnerId, OrganizationId = seed.OrgAId, Role = "Owner" };
        using var db = factory.CreateContext(ownerA);
        var sut = new BranchService(db, ownerA, new DateTimeProvider());

        var result = await sut.GetByIdAsync(seed.OrgABranchId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(seed.OrgABranchId, result.Value!.Id);
    }

    [Fact]
    public async Task ListAsync_OnlyReturnsBranchesForCurrentOrganization()
    {
        using var factory = new SqliteAppDbContextFactory();
        var seed = await SeedAsync(factory);

        var ownerA = new FakeCurrentUser { UserId = seed.OrgAOwnerId, OrganizationId = seed.OrgAId, Role = "Owner" };
        using var db = factory.CreateContext(ownerA);
        var sut = new BranchService(db, ownerA, new DateTimeProvider());

        var result = await sut.ListAsync(CancellationToken.None);

        Assert.True(result.IsSuccess);
        var ids = result.Value!.Select(b => b.Id).ToArray();
        Assert.Contains(seed.OrgABranchId, ids);
        Assert.DoesNotContain(seed.OrgBBranchId, ids);
    }
}
