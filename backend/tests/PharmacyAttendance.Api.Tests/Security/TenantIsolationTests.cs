using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Security;

/// <summary>
/// SRS §17 TC-SEC-01 ("Given owner A of org A and branch B1 of org B, When owner A
/// calls GET /branches/{B1}, Then the response is 404") exercised against
/// BranchService + the EF Core tenant query filter (DI-3 / NFR-SEC-003), backed
/// by an in-memory Sqlite provider so no live Postgres instance is required.
/// </summary>
public sealed class TenantIsolationTests
{
    [Fact]
    public async Task TC_SEC_01_GetByIdAsync_BranchFromAnotherOrganization_ReturnsNotFound()
    {
        using var factory = new SqliteAppDbContextFactory();
        var now = DateTimeOffset.UtcNow;

        Guid branchB1Id;
        Guid orgAId;
        using (var seed = factory.CreateContext())
        {
            var orgA = NewOrganization("Org A", now);
            var orgB = NewOrganization("Org B", now);
            var branchB1 = NewBranch(orgB.Id, "B1", now);

            seed.Organizations.AddRange(orgA, orgB);
            seed.Branches.Add(branchB1);
            await seed.SaveChangesAsync();

            branchB1Id = branchB1.Id;
            orgAId = orgA.Id;
        }

        var ownerA = new FakeCurrentUser { OrganizationId = orgAId, Role = nameof(UserRole.Owner) };
        using var ownerAContext = factory.CreateContext(ownerA);
        var sut = new BranchService(ownerAContext, ownerA, new DateTimeProvider());

        var result = await sut.GetByIdAsync(branchB1Id, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task GetByIdAsync_BranchInOwnOrganization_Succeeds()
    {
        using var factory = new SqliteAppDbContextFactory();
        var now = DateTimeOffset.UtcNow;

        Guid branchA1Id;
        Guid orgAId;
        using (var seed = factory.CreateContext())
        {
            var orgA = NewOrganization("Org A", now);
            var branchA1 = NewBranch(orgA.Id, "A1", now);

            seed.Organizations.Add(orgA);
            seed.Branches.Add(branchA1);
            await seed.SaveChangesAsync();

            branchA1Id = branchA1.Id;
            orgAId = orgA.Id;
        }

        var ownerA = new FakeCurrentUser { OrganizationId = orgAId, Role = nameof(UserRole.Owner) };
        using var ownerAContext = factory.CreateContext(ownerA);
        var sut = new BranchService(ownerAContext, ownerA, new DateTimeProvider());

        var result = await sut.GetByIdAsync(branchA1Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("A1", result.Value!.Name);
    }

    [Fact]
    public async Task ListAsync_OnlyReturnsBranchesForCallerOrganization()
    {
        using var factory = new SqliteAppDbContextFactory();
        var now = DateTimeOffset.UtcNow;

        Guid orgAId;
        using (var seed = factory.CreateContext())
        {
            var orgA = NewOrganization("Org A", now);
            var orgB = NewOrganization("Org B", now);

            seed.Organizations.AddRange(orgA, orgB);
            seed.Branches.AddRange(
                NewBranch(orgA.Id, "A1", now),
                NewBranch(orgA.Id, "A2", now),
                NewBranch(orgB.Id, "B1", now));
            await seed.SaveChangesAsync();

            orgAId = orgA.Id;
        }

        var ownerA = new FakeCurrentUser { OrganizationId = orgAId, Role = nameof(UserRole.Owner) };
        using var ownerAContext = factory.CreateContext(ownerA);
        var sut = new BranchService(ownerAContext, ownerA, new DateTimeProvider());

        var result = await sut.ListAsync(CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(["A1", "A2"], result.Value!.Select(b => b.Name).Order());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetByIdAsync_UnauthenticatedCaller_ReturnsForbidden(bool branchExists)
    {
        using var factory = new SqliteAppDbContextFactory();
        var now = DateTimeOffset.UtcNow;

        Guid someBranchId = Guid.NewGuid();
        if (branchExists)
        {
            using var seed = factory.CreateContext();
            var org = NewOrganization("Org A", now);
            var branch = NewBranch(org.Id, "A1", now);
            seed.Organizations.Add(org);
            seed.Branches.Add(branch);
            await seed.SaveChangesAsync();
            someBranchId = branch.Id;
        }

        var noOrgUser = new FakeCurrentUser { OrganizationId = null };
        using var context = factory.CreateContext(noOrgUser);
        var sut = new BranchService(context, noOrgUser, new DateTimeProvider());

        var result = await sut.GetByIdAsync(someBranchId, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    private static Organization NewOrganization(string name, DateTimeOffset now) => new()
    {
        Name = name,
        Timezone = "Africa/Cairo",
        CreatedAtUtc = now,
        UpdatedAtUtc = now
    };

    private static Branch NewBranch(Guid organizationId, string name, DateTimeOffset now) => new()
    {
        OrganizationId = organizationId,
        Name = name,
        Lat = 30.0444m,
        Lng = 31.2357m,
        RadiusM = 100,
        Status = BranchStatus.Active,
        CreatedAtUtc = now,
        UpdatedAtUtc = now
    };
}
