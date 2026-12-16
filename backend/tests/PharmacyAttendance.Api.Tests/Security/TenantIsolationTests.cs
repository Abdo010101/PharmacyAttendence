using PharmacyAttendance.Api.Tests.Security.TestSupport;
using PharmacyAttendance.Application.Features.Branches;
using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Security;

/// <summary>
/// TC-SEC-01 (SRS §9, NFR-SEC-003, DI-3): every query is scoped by organization_id and a user
/// from org A must never be able to read or act on org B's resources. Uses EF Core's InMemory
/// provider so the real AppDbContext.OnModelCreating tenant query filter runs without a live
/// PostgreSQL instance.
/// </summary>
public sealed class TenantIsolationTests
{
    private readonly Argon2PasswordHasher _passwordHasher = new();

    [Fact]
    public async Task BranchService_List_ReturnsOnlyCallersOrganizationBranches()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var (orgA, orgB) = (Guid.NewGuid(), Guid.NewGuid());

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            seedDb.Branches.Add(NewBranch(orgA, "Org A - Branch 1"));
            seedDb.Branches.Add(NewBranch(orgA, "Org A - Branch 2"));
            seedDb.Branches.Add(NewBranch(orgB, "Org B - Branch 1"));
            await seedDb.SaveChangesAsync();
        }

        var orgACurrentUser = new FakeCurrentUser { OrganizationId = orgA };
        await using var db = TestDbContextFactory.Create(orgACurrentUser, dbName);
        var sut = new BranchService(db, orgACurrentUser, new FakeDateTimeProvider());

        var result = await sut.ListAsync(CancellationToken.None);

        Assert.True(result.IsSuccess);
        var branches = Assert.IsAssignableFrom<IReadOnlyList<BranchDto>>(result.Value);
        Assert.Equal(2, branches.Count);
        Assert.All(branches, b => Assert.StartsWith("Org A", b.Name));
    }

    [Fact]
    public async Task EmployeeService_ResetDevice_CrossOrganizationEmployee_ReturnsNotFound()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var (orgA, orgB) = (Guid.NewGuid(), Guid.NewGuid());
        Guid orgBEmployeeId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var orgBEmployee = NewEmployee(orgB, UserRole.Employee, "Org B Employee");
            seedDb.Users.Add(orgBEmployee);
            seedDb.Devices.Add(new Device
            {
                OrganizationId = orgB,
                UserId = orgBEmployee.Id,
                Platform = "android",
                DeviceFingerprint = "fp-1",
                BoundAt = DateTimeOffset.UtcNow,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
            await seedDb.SaveChangesAsync();
            orgBEmployeeId = orgBEmployee.Id;
        }

        // Owner of org A tries to reset a device belonging to an org B employee.
        var orgAOwner = new FakeCurrentUser { OrganizationId = orgA, Role = "Owner" };
        await using var db = TestDbContextFactory.Create(orgAOwner, dbName);
        var sut = new EmployeeService(db, orgAOwner, _passwordHasher, new FakeDateTimeProvider());

        var result = await sut.ResetDeviceAsync(orgBEmployeeId, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task EmployeeService_ResetDevice_SameOrganizationEmployee_Succeeds()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgA = Guid.NewGuid();
        Guid employeeId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var employee = NewEmployee(orgA, UserRole.Employee, "Org A Employee");
            seedDb.Users.Add(employee);
            seedDb.Devices.Add(new Device
            {
                OrganizationId = orgA,
                UserId = employee.Id,
                Platform = "android",
                DeviceFingerprint = "fp-1",
                BoundAt = DateTimeOffset.UtcNow,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
            await seedDb.SaveChangesAsync();
            employeeId = employee.Id;
        }

        var orgAOwner = new FakeCurrentUser { OrganizationId = orgA, Role = "Owner" };
        await using var db = TestDbContextFactory.Create(orgAOwner, dbName);
        var sut = new EmployeeService(db, orgAOwner, _passwordHasher, new FakeDateTimeProvider());

        var result = await sut.ResetDeviceAsync(employeeId, CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task EmployeeService_Create_WithCrossOrganizationBranchId_ReturnsNotFound()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var (orgA, orgB) = (Guid.NewGuid(), Guid.NewGuid());
        Guid orgBBranchId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var orgBBranch = NewBranch(orgB, "Org B Branch");
            seedDb.Branches.Add(orgBBranch);
            await seedDb.SaveChangesAsync();
            orgBBranchId = orgBBranch.Id;
        }

        var orgAOwner = new FakeCurrentUser { OrganizationId = orgA, UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(orgAOwner, dbName);
        var sut = new EmployeeService(db, orgAOwner, _passwordHasher, new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("New Hire", "01012345678", null, "Employee", [orgBBranchId], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task EmployeeService_Create_ManagerCreatingAnotherManager_ReturnsForbidden()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgA = Guid.NewGuid();
        Guid branchId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var branch = NewBranch(orgA, "Org A Branch");
            seedDb.Branches.Add(branch);
            await seedDb.SaveChangesAsync();
            branchId = branch.Id;
        }

        var orgAManager = new FakeCurrentUser { OrganizationId = orgA, UserId = Guid.NewGuid(), Role = "Manager" };
        await using var db = TestDbContextFactory.Create(orgAManager, dbName);
        var sut = new EmployeeService(db, orgAManager, _passwordHasher, new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("New Manager", "01012345679", null, "Manager", [branchId], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task EmployeeService_Create_OwnerCreatingManager_Succeeds()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgA = Guid.NewGuid();
        Guid branchId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var branch = NewBranch(orgA, "Org A Branch");
            seedDb.Branches.Add(branch);
            await seedDb.SaveChangesAsync();
            branchId = branch.Id;
        }

        var orgAOwner = new FakeCurrentUser { OrganizationId = orgA, UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(orgAOwner, dbName);
        var sut = new EmployeeService(db, orgAOwner, _passwordHasher, new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("New Manager", "01012345680", null, "Manager", [branchId], null);
        var result = await sut.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task AppDbContext_DirectQuery_NeverReturnsOtherOrganizationRows()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var (orgA, orgB) = (Guid.NewGuid(), Guid.NewGuid());

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            seedDb.Branches.Add(NewBranch(orgA, "Org A Branch"));
            seedDb.Branches.Add(NewBranch(orgB, "Org B Branch"));
            await seedDb.SaveChangesAsync();
        }

        await using var db = TestDbContextFactory.Create(new FakeCurrentUser { OrganizationId = orgA }, dbName);

        var visibleBranches = await Task.FromResult(db.Branches.ToList());

        Assert.Single(visibleBranches);
        Assert.Equal(orgA, visibleBranches[0].OrganizationId);
    }

    private static Branch NewBranch(Guid organizationId, string name) => new()
    {
        OrganizationId = organizationId,
        Name = name,
        Lat = 30.0m,
        Lng = 31.0m,
        RadiusM = 100,
        Status = BranchStatus.Active,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow
    };

    private static User NewEmployee(Guid organizationId, UserRole role, string fullName) => new()
    {
        OrganizationId = organizationId,
        FullName = fullName,
        MobileE164 = "+2010" + Random.Shared.Next(10000000, 99999999),
        Role = role,
        Status = UserStatus.Active,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow
    };
}
