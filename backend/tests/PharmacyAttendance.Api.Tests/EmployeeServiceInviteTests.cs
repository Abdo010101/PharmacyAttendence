using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests;

/// <summary>
/// EmployeeService.RegenerateInviteAsync — POST /employees/{id}/invite (SRS
/// FR-AUTH-003 AC4 "the Owner can regenerate a code, which invalidates the
/// previous one"; FR-AUTH-006 password reset reuses the same mechanism;
/// FR-EMP-001 AC2 "a Manager cannot create/manage another Manager").
/// Exercises EmployeeService directly against a real AppDbContext backed by an
/// in-memory SQLite connection, with fakes for the current-user/clock
/// dependencies — no ASP.NET Core host or Hangfire involved.
/// </summary>
public sealed class EmployeeServiceInviteTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly Guid _orgId;
    private readonly Guid _branchId;
    private readonly Guid _otherBranchId;

    public EmployeeServiceInviteTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var db = CreateDbContext(currentUser: null);
        db.Database.EnsureCreated();

        var now = DateTimeOffset.UtcNow;
        var org = new Organization { Name = "Org A", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        db.Organizations.Add(org);
        _orgId = org.Id;

        var branch = new Branch { OrganizationId = _orgId, Name = "Branch A1", Lat = 30, Lng = 31, CreatedAtUtc = now, UpdatedAtUtc = now };
        var otherBranch = new Branch { OrganizationId = _orgId, Name = "Branch A2", Lat = 30, Lng = 31, CreatedAtUtc = now, UpdatedAtUtc = now };
        db.Branches.Add(branch);
        db.Branches.Add(otherBranch);
        db.SaveChanges();
        _branchId = branch.Id;
        _otherBranchId = otherBranch.Id;
    }

    [Fact]
    public async Task Owner_regenerating_invite_for_employee_returns_a_different_code_and_invalidates_the_old_one()
    {
        using var db = CreateDbContext(new FakeCurrentUser(_orgId, Guid.NewGuid(), nameof(UserRole.Owner)));
        var (employeeId, originalCode) = await SeedInvitedEmployeeAsync(db, UserRole.Employee, [_branchId]);
        var passwordHasher = new Argon2PasswordHasher();
        var service = new EmployeeService(db, db.CurrentUserForTest!, passwordHasher, new FakeDateTimeProvider());

        var result = await service.RegenerateInviteAsync(employeeId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(originalCode, result.Value!.InviteCode);

        var employee = await db.Users.AsNoTracking().SingleAsync(x => x.Id == employeeId);
        Assert.False(passwordHasher.Verify(originalCode, employee.InviteCodeHash!));
        Assert.True(passwordHasher.Verify(result.Value.InviteCode, employee.InviteCodeHash!));
    }

    [Fact]
    public async Task Regenerating_invite_for_an_owner_account_is_forbidden()
    {
        using var db = CreateDbContext(new FakeCurrentUser(_orgId, Guid.NewGuid(), nameof(UserRole.Owner)));
        var ownerId = await SeedOwnerAsync(db);
        var service = new EmployeeService(db, db.CurrentUserForTest!, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.RegenerateInviteAsync(ownerId, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task Regenerating_invite_for_a_deactivated_employee_is_forbidden()
    {
        using var db = CreateDbContext(new FakeCurrentUser(_orgId, Guid.NewGuid(), nameof(UserRole.Owner)));
        var (employeeId, _) = await SeedInvitedEmployeeAsync(db, UserRole.Employee, [_branchId], status: UserStatus.Inactive);
        var service = new EmployeeService(db, db.CurrentUserForTest!, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.RegenerateInviteAsync(employeeId, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task Regenerating_invite_for_a_nonexistent_employee_returns_not_found()
    {
        using var db = CreateDbContext(new FakeCurrentUser(_orgId, Guid.NewGuid(), nameof(UserRole.Owner)));
        var service = new EmployeeService(db, db.CurrentUserForTest!, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.RegenerateInviteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task Regenerating_invite_for_another_organizations_employee_returns_not_found()
    {
        using var otherOrgDb = CreateDbContext(currentUser: null);
        var now = DateTimeOffset.UtcNow;
        var otherOrg = new Organization { Name = "Org B", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        otherOrgDb.Organizations.Add(otherOrg);
        await otherOrgDb.SaveChangesAsync();
        var (employeeInOtherOrgId, _) = await SeedInvitedEmployeeAsync(otherOrgDb, UserRole.Employee, [], orgId: otherOrg.Id);

        using var db = CreateDbContext(new FakeCurrentUser(_orgId, Guid.NewGuid(), nameof(UserRole.Owner)));
        var service = new EmployeeService(db, db.CurrentUserForTest!, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.RegenerateInviteAsync(employeeInOtherOrgId, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task Manager_regenerating_invite_for_another_manager_is_forbidden()
    {
        using var db = CreateDbContext(currentUser: null);
        var (managerId, _) = await SeedInvitedEmployeeAsync(db, UserRole.Manager, [_branchId]);
        var (otherManagerId, _) = await SeedInvitedEmployeeAsync(db, UserRole.Manager, [_branchId]);

        using var callerDb = CreateDbContext(new FakeCurrentUser(_orgId, managerId, nameof(UserRole.Manager)));
        var service = new EmployeeService(callerDb, callerDb.CurrentUserForTest!, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.RegenerateInviteAsync(otherManagerId, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("FORBIDDEN", result.Error.Code);
    }

    [Fact]
    public async Task Manager_regenerating_invite_for_an_employee_outside_their_branches_returns_not_found()
    {
        using var db = CreateDbContext(currentUser: null);
        var (managerId, _) = await SeedInvitedEmployeeAsync(db, UserRole.Manager, [_branchId]);
        var (employeeId, _) = await SeedInvitedEmployeeAsync(db, UserRole.Employee, [_otherBranchId]);

        using var callerDb = CreateDbContext(new FakeCurrentUser(_orgId, managerId, nameof(UserRole.Manager)));
        var service = new EmployeeService(callerDb, callerDb.CurrentUserForTest!, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.RegenerateInviteAsync(employeeId, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task Manager_regenerating_invite_for_an_employee_in_their_own_branch_succeeds()
    {
        using var db = CreateDbContext(currentUser: null);
        var (managerId, _) = await SeedInvitedEmployeeAsync(db, UserRole.Manager, [_branchId]);
        var (employeeId, originalCode) = await SeedInvitedEmployeeAsync(db, UserRole.Employee, [_branchId]);

        using var callerDb = CreateDbContext(new FakeCurrentUser(_orgId, managerId, nameof(UserRole.Manager)));
        var service = new EmployeeService(callerDb, callerDb.CurrentUserForTest!, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.RegenerateInviteAsync(employeeId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(originalCode, result.Value!.InviteCode);
    }

    private TestAppDbContext CreateDbContext(ICurrentUser? currentUser)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        return new TestAppDbContext(options, currentUser);
    }

    private async Task<(Guid Id, string InviteCode)> SeedInvitedEmployeeAsync(AppDbContext db, UserRole role, Guid[] branchIds, UserStatus status = UserStatus.Invited, Guid? orgId = null)
    {
        var hasher = new Argon2PasswordHasher();
        var inviteCode = "ABC123";
        var now = DateTimeOffset.UtcNow;
        var user = new User
        {
            OrganizationId = orgId ?? _orgId,
            FullName = "Test " + role,
            MobileE164 = "+2010" + Random.Shared.Next(10000000, 99999999),
            Role = role,
            Status = status,
            InviteCodeHash = hasher.Hash(inviteCode),
            InviteExpiresAt = now.AddDays(7),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Users.Add(user);
        foreach (var branchId in branchIds)
        {
            db.EmployeeBranches.Add(new EmployeeBranch
            {
                OrganizationId = orgId ?? _orgId,
                UserId = user.Id,
                BranchId = branchId,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        }
        await db.SaveChangesAsync();
        return (user.Id, inviteCode);
    }

    private async Task<Guid> SeedOwnerAsync(AppDbContext db)
    {
        var now = DateTimeOffset.UtcNow;
        var owner = new User
        {
            OrganizationId = _orgId,
            FullName = "Owner",
            MobileE164 = "+2010" + Random.Shared.Next(10000000, 99999999),
            Role = UserRole.Owner,
            Status = UserStatus.Active,
            PasswordHash = "hash",
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Users.Add(owner);
        await db.SaveChangesAsync();
        return owner.Id;
    }

    public void Dispose() => _connection.Dispose();

    /// <summary>Exposes the <see cref="ICurrentUser"/> passed in, so tests can hand the same instance to <see cref="EmployeeService"/> that the context uses for its tenant filter.</summary>
    private sealed class TestAppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser? currentUser) : AppDbContext(options, currentUser)
    {
        public ICurrentUser? CurrentUserForTest { get; } = currentUser;
    }

    private sealed class FakeCurrentUser(Guid organizationId, Guid userId, string role) : ICurrentUser
    {
        public Guid? UserId { get; } = userId;
        public Guid? OrganizationId { get; } = organizationId;
        public string? Role { get; } = role;
        public Guid? DeviceId => null;
        public bool IsAuthenticated => true;
    }

    private sealed class FakeDateTimeProvider : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
