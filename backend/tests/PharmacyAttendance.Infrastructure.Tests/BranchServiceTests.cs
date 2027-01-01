using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Infrastructure.Tests;

// NFR-SEC-003 / TC-SEC-01: RBAC + tenant isolation must be enforced on every endpoint;
// a user from org A must get 404 (not org B's data) for org B's resources.
public class BranchServiceTests
{
    private static AppDbContext CreateDbContext(string dbName, TestCurrentUser currentUser)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new AppDbContext(options, currentUser);
    }

    private static Branch AddBranch(AppDbContext db, Guid organizationId, string name)
    {
        var now = DateTimeOffset.UtcNow;
        var branch = new Branch
        {
            OrganizationId = organizationId,
            Name = name,
            Lat = 30.0m,
            Lng = 31.0m,
            RadiusM = 100,
            Status = BranchStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Branches.Add(branch);
        db.SaveChanges();
        return branch;
    }

    [Fact]
    public async Task GetByIdAsync_BranchInOwnOrganization_ReturnsBranch()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgA = Guid.NewGuid();
        await using var seedDb = CreateDbContext(dbName, new TestCurrentUser { OrganizationId = orgA });
        var branch = AddBranch(seedDb, orgA, "Branch A1");

        var currentUser = new TestCurrentUser { OrganizationId = orgA };
        await using var db = CreateDbContext(dbName, currentUser);
        var service = new BranchService(db, currentUser, new DateTimeProvider());

        var result = await service.GetByIdAsync(branch.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(branch.Id, result.Value!.Id);
        Assert.Equal("Branch A1", result.Value.Name);
    }

    [Fact]
    public async Task GetByIdAsync_BranchInAnotherOrganization_ReturnsNotFound()
    {
        // TC-SEC-01: owner A of org A, branch B1 of org B -> GET /branches/{B1} is 404.
        var dbName = Guid.NewGuid().ToString();
        var orgA = Guid.NewGuid();
        var orgB = Guid.NewGuid();

        await using var seedDb = CreateDbContext(dbName, new TestCurrentUser { OrganizationId = orgB });
        var branchOfOrgB = AddBranch(seedDb, orgB, "Branch B1");

        var currentUser = new TestCurrentUser { OrganizationId = orgA };
        await using var db = CreateDbContext(dbName, currentUser);
        var service = new BranchService(db, currentUser, new DateTimeProvider());

        var result = await service.GetByIdAsync(branchOfOrgB.Id, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNotFound()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgA = Guid.NewGuid();
        var currentUser = new TestCurrentUser { OrganizationId = orgA };
        await using var db = CreateDbContext(dbName, currentUser);
        var service = new BranchService(db, currentUser, new DateTimeProvider());

        var result = await service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }
}
