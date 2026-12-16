using PharmacyAttendance.Api.Tests.Features.TestSupport;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Features.Branches;

/// <summary>FR-BRN-002: edit / deactivate branch.</summary>
public sealed class BranchServiceCrudTests
{
    [Fact]
    public async Task UpdateAsync_ChangesEditableFields()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgId = Guid.NewGuid();
        Guid branchId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var branch = new Branch
            {
                OrganizationId = orgId,
                Name = "Original",
                Lat = 30.0m,
                Lng = 31.0m,
                RadiusM = 100,
                Status = BranchStatus.Active,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            seedDb.Branches.Add(branch);
            await seedDb.SaveChangesAsync();
            branchId = branch.Id;
        }

        var owner = new FakeCurrentUser { OrganizationId = orgId, UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(owner, dbName);
        var sut = new BranchService(db, owner, new FakeDateTimeProvider());

        var request = new UpdateBranchRequest("Renamed", "New Address", 29.9m, 31.1m, 150);
        var result = await sut.UpdateAsync(branchId, request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Renamed", result.Value!.Name);
        Assert.Equal("New Address", result.Value.Address);
        Assert.Equal(150, result.Value.RadiusM);
    }

    [Fact]
    public async Task UpdateAsync_InvalidRadius_ReturnsValidationError()
    {
        var owner = new FakeCurrentUser { OrganizationId = Guid.NewGuid(), UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(owner);
        var sut = new BranchService(db, owner, new FakeDateTimeProvider());

        var request = new UpdateBranchRequest("Name", null, 30.0m, 31.0m, 9999);
        var result = await sut.UpdateAsync(Guid.NewGuid(), request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("VALIDATION_ERROR", result.Error.Code);
    }

    [Fact]
    public async Task UpdateAsync_UnknownBranch_ReturnsNotFound()
    {
        var owner = new FakeCurrentUser { OrganizationId = Guid.NewGuid(), UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(owner);
        var sut = new BranchService(db, owner, new FakeDateTimeProvider());

        var request = new UpdateBranchRequest("Name", null, 30.0m, 31.0m, 100);
        var result = await sut.UpdateAsync(Guid.NewGuid(), request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task DeactivateAsync_SetsStatusInactive()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgId = Guid.NewGuid();
        Guid branchId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var branch = new Branch
            {
                OrganizationId = orgId,
                Name = "Branch",
                Lat = 30.0m,
                Lng = 31.0m,
                RadiusM = 100,
                Status = BranchStatus.Active,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            seedDb.Branches.Add(branch);
            await seedDb.SaveChangesAsync();
            branchId = branch.Id;
        }

        var owner = new FakeCurrentUser { OrganizationId = orgId, UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(owner, dbName);
        var sut = new BranchService(db, owner, new FakeDateTimeProvider());

        var result = await sut.DeactivateAsync(branchId, CancellationToken.None);
        Assert.True(result.IsSuccess);

        await using var verifyDb = TestDbContextFactory.Create(owner, dbName);
        var branchAfter = await verifyDb.Branches.FindAsync(branchId);
        Assert.Equal(BranchStatus.Inactive, branchAfter!.Status);
    }

    [Fact]
    public async Task DeactivateAsync_UnknownBranch_ReturnsNotFound()
    {
        var owner = new FakeCurrentUser { OrganizationId = Guid.NewGuid(), UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(owner);
        var sut = new BranchService(db, owner, new FakeDateTimeProvider());

        var result = await sut.DeactivateAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }
}
