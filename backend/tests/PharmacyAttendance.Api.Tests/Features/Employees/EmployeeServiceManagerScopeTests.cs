using PharmacyAttendance.Api.Tests.Features.Employees.TestSupport;
using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Features.Employees;

// FR-EMP-001 / NFR-SEC-003: a Manager is limited to their own branches when assigning an employee.
public class EmployeeServiceManagerScopeTests
{
    private static (AppDbContext Db, FakeCurrentUser CurrentUser, Guid OrgId, Guid BranchInScopeId, Guid BranchOutOfScopeId) SeedOrgWithManager()
    {
        var currentUser = new FakeCurrentUser();
        var db = TestDbContextFactory.Create(currentUser);
        var now = DateTimeOffset.UtcNow;

        var org = new Organization { Name = "Org A", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        var branchInScope = new Branch { OrganizationId = org.Id, Name = "Branch In Scope", Lat = 30, Lng = 31, CreatedAtUtc = now, UpdatedAtUtc = now };
        var branchOutOfScope = new Branch { OrganizationId = org.Id, Name = "Branch Out Of Scope", Lat = 30, Lng = 31, CreatedAtUtc = now, UpdatedAtUtc = now };
        var manager = new User
        {
            OrganizationId = org.Id,
            FullName = "Manager One",
            MobileE164 = "+201000000001",
            Role = UserRole.Manager,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Organizations.Add(org);
        db.Branches.AddRange(branchInScope, branchOutOfScope);
        db.Users.Add(manager);
        db.SaveChanges();

        db.EmployeeBranches.Add(new EmployeeBranch
        {
            OrganizationId = org.Id,
            UserId = manager.Id,
            BranchId = branchInScope.Id,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        db.SaveChanges();

        currentUser.OrganizationId = org.Id;
        currentUser.UserId = manager.Id;
        currentUser.Role = UserRole.Manager.ToString();

        return (db, currentUser, org.Id, branchInScope.Id, branchOutOfScope.Id);
    }

    [Fact]
    public async Task CreateAsync_ManagerAssignsEmployeeToOwnBranch_Succeeds()
    {
        var (db, currentUser, _, branchInScopeId, _) = SeedOrgWithManager();
        var service = new EmployeeService(db, currentUser, new FakePasswordHasher(), new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("New Employee", "+201000000099", null, "Employee", [branchInScopeId], null);
        var result = await service.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task CreateAsync_ManagerAssignsEmployeeOutsideOwnBranch_ReturnsForbidden()
    {
        var (db, currentUser, _, _, branchOutOfScopeId) = SeedOrgWithManager();
        var service = new EmployeeService(db, currentUser, new FakePasswordHasher(), new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("New Employee", "+201000000099", null, "Employee", [branchOutOfScopeId], null);
        var result = await service.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task CreateAsync_ManagerAssignsEmployeeToMixOfInAndOutOfScopeBranches_ReturnsForbidden()
    {
        var (db, currentUser, _, branchInScopeId, branchOutOfScopeId) = SeedOrgWithManager();
        var service = new EmployeeService(db, currentUser, new FakePasswordHasher(), new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("New Employee", "+201000000099", null, "Employee", [branchInScopeId, branchOutOfScopeId], null);
        var result = await service.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task CreateAsync_OwnerAssignsEmployeeToAnyOrgBranch_Succeeds()
    {
        var (db, currentUser, _, _, branchOutOfScopeId) = SeedOrgWithManager();
        currentUser.Role = UserRole.Owner.ToString();
        currentUser.UserId = Guid.NewGuid();
        var service = new EmployeeService(db, currentUser, new FakePasswordHasher(), new FakeDateTimeProvider());

        var request = new CreateEmployeeRequest("New Employee", "+201000000099", null, "Employee", [branchOutOfScopeId], null);
        var result = await service.CreateAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
    }
}
