using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Infrastructure.Services;
using PharmacyAttendance.Infrastructure.Tests.TestSupport;

namespace PharmacyAttendance.Infrastructure.Tests;

/// <summary>
/// NFR-SEC-003 / DI-3: every query must be scoped by organization_id.
/// TC-SEC-01 (SRS §16): "Given owner A of org A and branch B1 of org B, when owner A calls
/// GET /branches/{B1}, then the response is 404." Verified here at the service layer against
/// a real EF Core provider (Sqlite in-memory) so the production tenant query filter in
/// AppDbContext.OnModelCreating is exercised end-to-end, with no external Postgres instance.
/// </summary>
public sealed class BranchServiceTenantIsolationTests
{
    [Fact]
    public async Task GetByIdAsync_BranchFromAnotherOrganization_ReturnsNotFound_TC_SEC_01()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var (orgA, orgB, _, branchB) = await TestDataSeeder.SeedTwoOrgsWithBranchesAsync(fixture);

        var ownerA = new FakeCurrentUser { OrganizationId = orgA.Id, UserId = Guid.NewGuid(), Role = "Owner" };
        using var db = fixture.CreateContext(ownerA);
        var sut = new BranchService(db, ownerA, new DateTimeProvider());

        var result = await sut.GetByIdAsync(branchB.Id, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
        _ = orgB; // org B only exists to prove branchB belongs to a different tenant
    }

    [Fact]
    public async Task GetByIdAsync_BranchFromOwnOrganization_ReturnsBranch()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var (orgA, _, branchA, _) = await TestDataSeeder.SeedTwoOrgsWithBranchesAsync(fixture);

        var ownerA = new FakeCurrentUser { OrganizationId = orgA.Id, UserId = Guid.NewGuid(), Role = "Owner" };
        using var db = fixture.CreateContext(ownerA);
        var sut = new BranchService(db, ownerA, new DateTimeProvider());

        var result = await sut.GetByIdAsync(branchA.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(branchA.Id, result.Value!.Id);
    }

    [Fact]
    public async Task ListAsync_OnlyReturnsBranchesForCallersOrganization()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var (orgA, _, branchA, _) = await TestDataSeeder.SeedTwoOrgsWithBranchesAsync(fixture);

        var ownerA = new FakeCurrentUser { OrganizationId = orgA.Id, UserId = Guid.NewGuid(), Role = "Owner" };
        using var db = fixture.CreateContext(ownerA);
        var sut = new BranchService(db, ownerA, new DateTimeProvider());

        var result = await sut.ListAsync(CancellationToken.None);

        Assert.True(result.IsSuccess);
        var branch = Assert.Single(result.Value!);
        Assert.Equal(branchA.Id, branch.Id);
    }

    [Fact]
    public async Task CreateAsync_WithoutOrganizationContext_ReturnsForbidden()
    {
        using var fixture = new SqliteAppDbContextFixture();
        var unauthenticated = new FakeCurrentUser();
        using var db = fixture.CreateContext(unauthenticated);
        var sut = new BranchService(db, unauthenticated, new DateTimeProvider());

        var result = await sut.CreateAsync(new CreateBranchRequest("Branch X", null, 30m, 31m, 100), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }
}
