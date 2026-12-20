using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests;

// FR-BRN-002: edit / deactivate branch.
public sealed class BranchServiceTests
{
    private static AppDbContext NewDb(TestCurrentUser currentUser)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options, currentUser);
    }

    private static Branch SeedBranch(AppDbContext db, Guid organizationId, string name = "Main Branch")
    {
        var branch = new Branch
        {
            OrganizationId = organizationId,
            Name = name,
            Address = "Original address",
            Lat = 30.0m,
            Lng = 31.0m,
            RadiusM = 100,
            Status = BranchStatus.Active,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        db.Branches.Add(branch);
        db.SaveChanges();
        return branch;
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsBranch_WhenItExistsInOwnOrganization()
    {
        var orgId = Guid.NewGuid();
        var currentUser = new TestCurrentUser { OrganizationId = orgId, Role = "Owner" };
        await using var db = NewDb(currentUser);
        var branch = SeedBranch(db, orgId);
        var service = new BranchService(db, currentUser, new TestDateTimeProvider());

        var result = await service.GetByIdAsync(branch.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(branch.Id, result.Value!.Id);
        Assert.Equal("Main Branch", result.Value.Name);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNotFound_WhenBranchBelongsToAnotherOrganization()
    {
        var otherOrgId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var seedingUser = new TestCurrentUser { OrganizationId = otherOrgId };
        await using var seedDb = new AppDbContext(options, seedingUser);
        var foreignBranch = SeedBranch(seedDb, otherOrgId);

        var currentUser = new TestCurrentUser { OrganizationId = Guid.NewGuid(), Role = "Owner" };
        await using var db = new AppDbContext(options, currentUser);
        var service = new BranchService(db, currentUser, new TestDateTimeProvider());

        var result = await service.GetByIdAsync(foreignBranch.Id, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFields_WhenRequestIsValid()
    {
        var orgId = Guid.NewGuid();
        var currentUser = new TestCurrentUser { OrganizationId = orgId, Role = "Owner" };
        await using var db = NewDb(currentUser);
        var branch = SeedBranch(db, orgId);
        var clock = new TestDateTimeProvider { UtcNow = new DateTimeOffset(2026, 12, 21, 0, 0, 0, TimeSpan.Zero) };
        var service = new BranchService(db, currentUser, clock);

        var request = new UpdateBranchRequest("Renamed Branch", "New address", 29.9m, 31.2m, 200);
        var result = await service.UpdateAsync(branch.Id, request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Renamed Branch", result.Value!.Name);
        Assert.Equal("New address", result.Value.Address);
        Assert.Equal(200, result.Value.RadiusM);

        var reloaded = await db.Branches.AsNoTracking().SingleAsync(x => x.Id == branch.Id);
        Assert.Equal("Renamed Branch", reloaded.Name);
        Assert.Equal(clock.UtcNow, reloaded.UpdatedAtUtc);
    }

    [Theory]
    [InlineData("", 100)]
    [InlineData("ok name", 49)]
    [InlineData("ok name", 501)]
    public async Task UpdateAsync_ReturnsValidationError_WhenRequestIsInvalid(string name, int radiusM)
    {
        var orgId = Guid.NewGuid();
        var currentUser = new TestCurrentUser { OrganizationId = orgId, Role = "Owner" };
        await using var db = NewDb(currentUser);
        var branch = SeedBranch(db, orgId);
        var service = new BranchService(db, currentUser, new TestDateTimeProvider());

        var request = new UpdateBranchRequest(name, null, 30.0m, 31.0m, radiusM);
        var result = await service.UpdateAsync(branch.Id, request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("VALIDATION_ERROR", result.Error.Code);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNotFound_WhenBranchDoesNotExist()
    {
        var orgId = Guid.NewGuid();
        var currentUser = new TestCurrentUser { OrganizationId = orgId, Role = "Owner" };
        await using var db = NewDb(currentUser);
        var service = new BranchService(db, currentUser, new TestDateTimeProvider());

        var request = new UpdateBranchRequest("Name", null, 30.0m, 31.0m, 100);
        var result = await service.UpdateAsync(Guid.NewGuid(), request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task DeactivateAsync_SetsStatusInactive_WhenBranchIsActive()
    {
        var orgId = Guid.NewGuid();
        var currentUser = new TestCurrentUser { OrganizationId = orgId, Role = "Owner" };
        await using var db = NewDb(currentUser);
        var branch = SeedBranch(db, orgId);
        var service = new BranchService(db, currentUser, new TestDateTimeProvider());

        var result = await service.DeactivateAsync(branch.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var reloaded = await db.Branches.AsNoTracking().SingleAsync(x => x.Id == branch.Id);
        Assert.Equal(BranchStatus.Inactive, reloaded.Status);
    }

    [Fact]
    public async Task DeactivateAsync_ReturnsNotFound_WhenBranchBelongsToAnotherOrganization()
    {
        var otherOrgId = Guid.NewGuid();
        var seedingUser = new TestCurrentUser { OrganizationId = otherOrgId };
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var seedDb = new AppDbContext(options, seedingUser);
        var foreignBranch = SeedBranch(seedDb, otherOrgId);

        var currentUser = new TestCurrentUser { OrganizationId = Guid.NewGuid(), Role = "Owner" };
        await using var db = new AppDbContext(options, currentUser);
        var service = new BranchService(db, currentUser, new TestDateTimeProvider());

        var result = await service.DeactivateAsync(foreignBranch.Id, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }
}
