using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests;

/// <summary>TC-SEC-01 (SRS §16, §17 traceability BG-4): "Given owner A of org A and branch B1
/// of org B, when owner A calls GET /branches/{B1}, then the response is 404." Also covers
/// NFR-SEC-003 (tenant isolation enforced on every endpoint) and DI-3 (every query filters by
/// organization_id) for the Branches list/detail paths.</summary>
public sealed class BranchTenantIsolationTests : IDisposable
{
    private readonly SqliteTestDbContextFactory _factory = new();
    private readonly Guid _orgAId;
    private readonly Guid _orgBId;
    private readonly Guid _ownerAId;
    private Branch _branchB1 = null!;

    public BranchTenantIsolationTests()
    {
        using var seedDb = _factory.CreateContext(); // no CurrentOrganizationId set yet: filter is a no-op
        var now = DateTimeOffset.UtcNow;

        var orgA = new Organization { Name = "Org A", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        var orgB = new Organization { Name = "Org B", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        seedDb.Organizations.Add(orgA);
        seedDb.Organizations.Add(orgB);
        _orgAId = orgA.Id;
        _orgBId = orgB.Id;

        var ownerA = new User
        {
            OrganizationId = _orgAId,
            FullName = "Owner A",
            MobileE164 = "+201000000001",
            Role = UserRole.Owner,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        seedDb.Users.Add(ownerA);
        _ownerAId = ownerA.Id;

        _branchB1 = new Branch
        {
            OrganizationId = _orgBId,
            Name = "Org B Branch 1",
            Lat = 30.0m,
            Lng = 31.0m,
            RadiusM = 100,
            Status = BranchStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        seedDb.Branches.Add(_branchB1);

        seedDb.Branches.Add(new Branch
        {
            OrganizationId = _orgAId,
            Name = "Org A Branch 1",
            Lat = 30.1m,
            Lng = 31.1m,
            RadiusM = 100,
            Status = BranchStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        seedDb.SaveChanges();
    }

    [Fact]
    public async Task GetById_CrossOrgBranch_ReturnsNotFound()
    {
        _factory.CurrentUser.UserId = _ownerAId;
        _factory.CurrentUser.OrganizationId = _orgAId;
        _factory.CurrentUser.Role = nameof(UserRole.Owner);

        await using var db = _factory.CreateContext();
        var sut = new BranchService(db, _factory.CurrentUser, new FakeDateTimeProvider());

        var result = await sut.GetByIdAsync(_branchB1.Id, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task GetById_OwnOrgBranch_Succeeds()
    {
        _factory.CurrentUser.UserId = _ownerAId;
        _factory.CurrentUser.OrganizationId = _orgAId;
        _factory.CurrentUser.Role = nameof(UserRole.Owner);

        await using var db = _factory.CreateContext();
        var ownBranch = db.Branches.First(b => b.OrganizationId == _orgAId);
        var sut = new BranchService(db, _factory.CurrentUser, new FakeDateTimeProvider());

        var result = await sut.GetByIdAsync(ownBranch.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ownBranch.Id, result.Value!.Id);
    }

    [Fact]
    public async Task List_OnlyReturnsBranchesForCallerOrganization()
    {
        _factory.CurrentUser.UserId = _ownerAId;
        _factory.CurrentUser.OrganizationId = _orgAId;
        _factory.CurrentUser.Role = nameof(UserRole.Owner);

        await using var db = _factory.CreateContext();
        var sut = new BranchService(db, _factory.CurrentUser, new FakeDateTimeProvider());

        var result = await sut.ListAsync(CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.All(result.Value!, dto => Assert.NotEqual(_branchB1.Id, dto.Id));
        Assert.DoesNotContain(result.Value!, dto => dto.Name == "Org B Branch 1");
    }

    public void Dispose() => _factory.Dispose();
}
