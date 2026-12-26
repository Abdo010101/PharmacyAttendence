using PharmacyAttendance.Api.Tests.Features.Employees.ScheduleTestSupport;
using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Features.Employees;

// FR-EMP-004: weekly schedule (PUT /employees/{id}/schedule, owner only).
public sealed class EmployeeServiceScheduleTests
{
    private static WeeklyScheduleEntryRequest[] FullWeek(Guid branchId, Weekday dayOff = Weekday.Friday) =>
        Enum.GetValues<Weekday>()
            .Select(day => day == dayOff
                ? new WeeklyScheduleEntryRequest((int)day, true, null, null, null)
                : new WeeklyScheduleEntryRequest((int)day, false, new TimeOnly(9, 0), new TimeOnly(17, 0), branchId))
            .ToArray();

    private static (FakeCurrentUser CurrentUser, Infrastructure.Persistence.AppDbContext Db, Guid OrgId, Guid BranchId, Guid EmployeeId) SeedOrgWithEmployee()
    {
        var currentUser = new FakeCurrentUser();
        var db = TestDbContextFactory.Create(currentUser);

        var org = new Organization { Name = "Pharmacy A", Timezone = "Africa/Cairo", CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };
        var branch = new Branch { OrganizationId = org.Id, Name = "HQ", Lat = 30, Lng = 31, CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };
        var owner = new User { OrganizationId = org.Id, FullName = "Owner", MobileE164 = "+201000000001", Role = UserRole.Owner, Status = UserStatus.Active, CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };
        var employee = new User { OrganizationId = org.Id, FullName = "Employee", MobileE164 = "+201000000002", Role = UserRole.Employee, Status = UserStatus.Active, CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };
        var employeeBranch = new EmployeeBranch { OrganizationId = org.Id, UserId = employee.Id, BranchId = branch.Id, CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };

        db.Organizations.Add(org);
        db.Branches.Add(branch);
        db.Users.AddRange(owner, employee);
        db.EmployeeBranches.Add(employeeBranch);
        db.SaveChanges();

        currentUser.OrganizationId = org.Id;
        currentUser.UserId = owner.Id;
        currentUser.Role = nameof(UserRole.Owner);

        return (currentUser, db, org.Id, branch.Id, employee.Id);
    }

    [Fact]
    public async Task SetScheduleAsync_WithValidWeek_PersistsAllSevenDays()
    {
        var (currentUser, db, _, branchId, employeeId) = SeedOrgWithEmployee();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.SetScheduleAsync(employeeId, new SetWeeklyScheduleRequest(FullWeek(branchId)), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(7, result.Value.Count);
        Assert.Single(result.Value, d => d.IsDayOff);
        Assert.Equal(6, result.Value.Count(d => !d.IsDayOff));
        Assert.All(result.Value.Where(d => !d.IsDayOff), d => Assert.Equal(branchId, d.BranchId));
        Assert.Equal(7, db.EmployeeScheduleEntries.Count(x => x.UserId == employeeId));
    }

    [Fact]
    public async Task SetScheduleAsync_CalledTwice_ReplacesThePreviousSchedule()
    {
        var (currentUser, db, _, branchId, employeeId) = SeedOrgWithEmployee();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        await service.SetScheduleAsync(employeeId, new SetWeeklyScheduleRequest(FullWeek(branchId, Weekday.Friday)), CancellationToken.None);
        var second = await service.SetScheduleAsync(employeeId, new SetWeeklyScheduleRequest(FullWeek(branchId, Weekday.Saturday)), CancellationToken.None);

        Assert.True(second.IsSuccess);
        Assert.Equal(7, db.EmployeeScheduleEntries.Count(x => x.UserId == employeeId));
        Assert.True(second.Value.Single(d => d.Weekday == (int)Weekday.Saturday).IsDayOff);
        Assert.False(second.Value.Single(d => d.Weekday == (int)Weekday.Friday).IsDayOff);
    }

    [Fact]
    public async Task SetScheduleAsync_WithMissingWeekday_ReturnsValidationError()
    {
        var (currentUser, db, _, branchId, employeeId) = SeedOrgWithEmployee();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());
        var sixDays = FullWeek(branchId).Take(6).ToArray();

        var result = await service.SetScheduleAsync(employeeId, new SetWeeklyScheduleRequest(sixDays), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("VALIDATION_ERROR", result.Error.Code);
    }

    [Fact]
    public async Task SetScheduleAsync_WithDuplicateWeekday_ReturnsValidationError()
    {
        var (currentUser, db, _, branchId, employeeId) = SeedOrgWithEmployee();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());
        var days = FullWeek(branchId);
        days[6] = days[0]; // duplicate Sunday, Saturday missing

        var result = await service.SetScheduleAsync(employeeId, new SetWeeklyScheduleRequest(days), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("VALIDATION_ERROR", result.Error.Code);
    }

    [Fact]
    public async Task SetScheduleAsync_DayOffWithShiftTimes_ReturnsValidationError()
    {
        var (currentUser, db, _, branchId, employeeId) = SeedOrgWithEmployee();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());
        var days = FullWeek(branchId);
        days[0] = new WeeklyScheduleEntryRequest(days[0].Weekday, true, new TimeOnly(9, 0), null, null);

        var result = await service.SetScheduleAsync(employeeId, new SetWeeklyScheduleRequest(days), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("VALIDATION_ERROR", result.Error.Code);
    }

    [Fact]
    public async Task SetScheduleAsync_WorkingDayMissingBranch_ReturnsValidationError()
    {
        var (currentUser, db, _, branchId, employeeId) = SeedOrgWithEmployee();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());
        var days = FullWeek(branchId);
        var sunday = days[0];
        days[0] = new WeeklyScheduleEntryRequest(sunday.Weekday, false, sunday.ShiftStart, sunday.ShiftEnd, null);

        var result = await service.SetScheduleAsync(employeeId, new SetWeeklyScheduleRequest(days), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("VALIDATION_ERROR", result.Error.Code);
    }

    [Fact]
    public async Task SetScheduleAsync_WorkingDayWithEqualStartAndEnd_ReturnsValidationError()
    {
        var (currentUser, db, _, branchId, employeeId) = SeedOrgWithEmployee();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());
        var days = FullWeek(branchId);
        var sunday = days[0];
        days[0] = new WeeklyScheduleEntryRequest(sunday.Weekday, false, new TimeOnly(9, 0), new TimeOnly(9, 0), branchId);

        var result = await service.SetScheduleAsync(employeeId, new SetWeeklyScheduleRequest(days), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("VALIDATION_ERROR", result.Error.Code);
    }

    [Fact]
    public async Task SetScheduleAsync_WithBranchNotAssignedToEmployee_ReturnsNotFound()
    {
        var (currentUser, db, orgId, _, employeeId) = SeedOrgWithEmployee();
        var otherBranch = new Branch { OrganizationId = orgId, Name = "Other Branch", Lat = 30, Lng = 31, CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };
        db.Branches.Add(otherBranch);
        db.SaveChanges();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.SetScheduleAsync(employeeId, new SetWeeklyScheduleRequest(FullWeek(otherBranch.Id)), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task SetScheduleAsync_ForOwnerTarget_ReturnsValidationError()
    {
        var (currentUser, db, orgId, branchId, _) = SeedOrgWithEmployee();
        var owner = db.Users.Local.First(u => u.Role == UserRole.Owner);
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.SetScheduleAsync(owner.Id, new SetWeeklyScheduleRequest(FullWeek(branchId)), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("VALIDATION_ERROR", result.Error.Code);
    }

    [Fact]
    public async Task SetScheduleAsync_ForNonExistentEmployee_ReturnsNotFound()
    {
        var (currentUser, db, _, branchId, _) = SeedOrgWithEmployee();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        var result = await service.SetScheduleAsync(Guid.NewGuid(), new SetWeeklyScheduleRequest(FullWeek(branchId)), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public async Task SetScheduleAsync_ForEmployeeInAnotherOrganization_ReturnsNotFound()
    {
        var (currentUser, db, _, branchId, _) = SeedOrgWithEmployee();
        var otherOrg = new Organization { Name = "Pharmacy B", Timezone = "Africa/Cairo", CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };
        var otherEmployee = new User { OrganizationId = otherOrg.Id, FullName = "Other Employee", MobileE164 = "+201000000099", Role = UserRole.Employee, Status = UserStatus.Active, CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };
        db.Organizations.Add(otherOrg);
        db.Users.Add(otherEmployee);
        db.SaveChanges();
        var service = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), new FakeDateTimeProvider());

        // Tenant isolation (DI-3, NFR-SEC-003): the global query filter hides users outside the caller's org.
        var result = await service.SetScheduleAsync(otherEmployee.Id, new SetWeeklyScheduleRequest(FullWeek(branchId)), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
    }
}
