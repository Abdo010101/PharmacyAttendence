using PharmacyAttendance.Api.Tests.Features.TestSupport;
using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Features.Employees;

/// <summary>FR-EMP-002/003: employee list, detail, edit and deactivate.</summary>
public sealed class EmployeeServiceCrudTests
{
    private readonly Argon2PasswordHasher _passwordHasher = new();

    [Fact]
    public async Task ListAsync_OwnerSeesAllOrganizationEmployees()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgId = Guid.NewGuid();

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            seedDb.Users.Add(NewEmployee(orgId, "Alice"));
            seedDb.Users.Add(NewEmployee(orgId, "Bob"));
            await seedDb.SaveChangesAsync();
        }

        var owner = new FakeCurrentUser { OrganizationId = orgId, UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(owner, dbName);
        var sut = new EmployeeService(db, owner, _passwordHasher, new FakeDateTimeProvider());

        var result = await sut.ListAsync(new EmployeeListQuery(null, null, null), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
    }

    [Fact]
    public async Task ListAsync_ManagerOnlySeesEmployeesOnTheirOwnBranches()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgId = Guid.NewGuid();

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var managerBranch = NewBranch(orgId, "Manager Branch");
            var otherBranch = NewBranch(orgId, "Other Branch");
            seedDb.Branches.Add(managerBranch);
            seedDb.Branches.Add(otherBranch);

            var manager = NewEmployee(orgId, "Manager One", UserRole.Manager);
            seedDb.Users.Add(manager);

            var sameBranchEmployee = NewEmployee(orgId, "Same Branch Employee");
            var otherBranchEmployee = NewEmployee(orgId, "Other Branch Employee");
            seedDb.Users.Add(sameBranchEmployee);
            seedDb.Users.Add(otherBranchEmployee);

            await seedDb.SaveChangesAsync();

            seedDb.EmployeeBranches.Add(NewEmployeeBranch(orgId, manager.Id, managerBranch.Id));
            seedDb.EmployeeBranches.Add(NewEmployeeBranch(orgId, sameBranchEmployee.Id, managerBranch.Id));
            seedDb.EmployeeBranches.Add(NewEmployeeBranch(orgId, otherBranchEmployee.Id, otherBranch.Id));
            await seedDb.SaveChangesAsync();

            var managerUser = new FakeCurrentUser { OrganizationId = orgId, UserId = manager.Id, Role = "Manager" };
            await using var db = TestDbContextFactory.Create(managerUser, dbName);
            var sut = new EmployeeService(db, managerUser, _passwordHasher, new FakeDateTimeProvider());

            var result = await sut.ListAsync(new EmployeeListQuery(null, null, null), CancellationToken.None);

            Assert.True(result.IsSuccess);
            // The manager's own branch includes themself and "Same Branch Employee", but not
            // "Other Branch Employee" who is only assigned to a branch the manager has no access to.
            Assert.Equal(2, result.Value!.Count);
            Assert.Contains(result.Value, e => e.FullName == "Same Branch Employee");
            Assert.DoesNotContain(result.Value, e => e.FullName == "Other Branch Employee");
        }
    }

    [Fact]
    public async Task GetByIdAsync_ManagerCannotAccessEmployeeOutsideTheirBranches()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        Guid otherEmployeeId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var managerBranch = NewBranch(orgId, "Manager Branch");
            var otherBranch = NewBranch(orgId, "Other Branch");
            seedDb.Branches.Add(managerBranch);
            seedDb.Branches.Add(otherBranch);

            var manager = NewEmployee(orgId, "Manager One", UserRole.Manager);
            var otherEmployee = NewEmployee(orgId, "Outside Employee");
            seedDb.Users.Add(manager);
            seedDb.Users.Add(otherEmployee);
            await seedDb.SaveChangesAsync();

            seedDb.EmployeeBranches.Add(NewEmployeeBranch(orgId, manager.Id, managerBranch.Id));
            seedDb.EmployeeBranches.Add(NewEmployeeBranch(orgId, otherEmployee.Id, otherBranch.Id));
            await seedDb.SaveChangesAsync();

            managerId = manager.Id;
            otherEmployeeId = otherEmployee.Id;
        }

        var managerUser = new FakeCurrentUser { OrganizationId = orgId, UserId = managerId, Role = "Manager" };
        await using var db = TestDbContextFactory.Create(managerUser, dbName);
        var sut = new EmployeeService(db, managerUser, _passwordHasher, new FakeDateTimeProvider());

        var result = await sut.GetByIdAsync(otherEmployeeId, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task UpdateAsync_ChangesFieldsAndBranchAssignments()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgId = Guid.NewGuid();
        Guid employeeId, newBranchId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var originalBranch = NewBranch(orgId, "Original Branch");
            var newBranch = NewBranch(orgId, "New Branch");
            seedDb.Branches.Add(originalBranch);
            seedDb.Branches.Add(newBranch);

            var employee = NewEmployee(orgId, "Employee");
            seedDb.Users.Add(employee);
            await seedDb.SaveChangesAsync();

            seedDb.EmployeeBranches.Add(NewEmployeeBranch(orgId, employee.Id, originalBranch.Id));
            await seedDb.SaveChangesAsync();

            employeeId = employee.Id;
            newBranchId = newBranch.Id;
        }

        var owner = new FakeCurrentUser { OrganizationId = orgId, UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(owner, dbName);
        var sut = new EmployeeService(db, owner, _passwordHasher, new FakeDateTimeProvider());

        var request = new UpdateEmployeeRequest("Renamed Employee", "01099998888", "Pharmacist", "Employee", [newBranchId], null);
        var result = await sut.UpdateAsync(employeeId, request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Renamed Employee", result.Value!.FullName);
        Assert.Equal([newBranchId], result.Value.BranchIds);
    }

    [Fact]
    public async Task UpdateAsync_ManagerPromotingToManager_ReturnsForbidden()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        Guid employeeId, branchId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var branch = NewBranch(orgId, "Branch");
            seedDb.Branches.Add(branch);

            var manager = NewEmployee(orgId, "Manager One", UserRole.Manager);
            var employee = NewEmployee(orgId, "Employee");
            seedDb.Users.Add(manager);
            seedDb.Users.Add(employee);
            await seedDb.SaveChangesAsync();

            seedDb.EmployeeBranches.Add(NewEmployeeBranch(orgId, manager.Id, branch.Id));
            seedDb.EmployeeBranches.Add(NewEmployeeBranch(orgId, employee.Id, branch.Id));
            await seedDb.SaveChangesAsync();

            managerId = manager.Id;
            employeeId = employee.Id;
            branchId = branch.Id;
        }

        var managerUser = new FakeCurrentUser { OrganizationId = orgId, UserId = managerId, Role = "Manager" };
        await using var db = TestDbContextFactory.Create(managerUser, dbName);
        var sut = new EmployeeService(db, managerUser, _passwordHasher, new FakeDateTimeProvider());

        var request = new UpdateEmployeeRequest("Employee", "01099998888", null, "Manager", [branchId], null);
        var result = await sut.UpdateAsync(employeeId, request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task DeactivateAsync_SetsStatusInactiveUnbindsDeviceAndRevokesTokens()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var orgId = Guid.NewGuid();
        Guid employeeId;

        await using (var seedDb = TestDbContextFactory.Create(new FakeCurrentUser(), dbName))
        {
            var employee = NewEmployee(orgId, "Employee");
            seedDb.Users.Add(employee);
            await seedDb.SaveChangesAsync();

            seedDb.Devices.Add(new Device
            {
                OrganizationId = orgId,
                UserId = employee.Id,
                Platform = "android",
                DeviceFingerprint = "fp-1",
                BoundAt = DateTimeOffset.UtcNow,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
            seedDb.RefreshTokens.Add(new RefreshToken
            {
                OrganizationId = orgId,
                UserId = employee.Id,
                TokenHash = "hash-1",
                FamilyId = Guid.NewGuid().ToString("N"),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
            await seedDb.SaveChangesAsync();

            employeeId = employee.Id;
        }

        var owner = new FakeCurrentUser { OrganizationId = orgId, UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(owner, dbName);
        var sut = new EmployeeService(db, owner, _passwordHasher, new FakeDateTimeProvider());

        var result = await sut.DeactivateAsync(employeeId, CancellationToken.None);
        Assert.True(result.IsSuccess);

        await using var verifyDb = TestDbContextFactory.Create(owner, dbName);
        var employeeAfter = await verifyDb.Users.FindAsync(employeeId);
        Assert.Equal(UserStatus.Inactive, employeeAfter!.Status);

        var device = verifyDb.Devices.Single(d => d.UserId == employeeId);
        Assert.NotNull(device.UnboundAt);

        var token = verifyDb.RefreshTokens.Single(t => t.UserId == employeeId);
        Assert.NotNull(token.RevokedAt);
    }

    [Fact]
    public async Task DeactivateAsync_UnknownEmployee_ReturnsNotFound()
    {
        var owner = new FakeCurrentUser { OrganizationId = Guid.NewGuid(), UserId = Guid.NewGuid(), Role = "Owner" };
        await using var db = TestDbContextFactory.Create(owner);
        var sut = new EmployeeService(db, owner, _passwordHasher, new FakeDateTimeProvider());

        var result = await sut.DeactivateAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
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

    private static User NewEmployee(Guid organizationId, string fullName, UserRole role = UserRole.Employee) => new()
    {
        OrganizationId = organizationId,
        FullName = fullName,
        MobileE164 = "+2010" + Random.Shared.Next(10000000, 99999999),
        Role = role,
        Status = UserStatus.Active,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow
    };

    private static EmployeeBranch NewEmployeeBranch(Guid organizationId, Guid userId, Guid branchId) => new()
    {
        OrganizationId = organizationId,
        UserId = userId,
        BranchId = branchId,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow
    };
}
