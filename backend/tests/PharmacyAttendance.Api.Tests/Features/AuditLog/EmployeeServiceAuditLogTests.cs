using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests.Features.AuditLog;

public class EmployeeServiceAuditLogTests
{
    [Fact]
    public async Task CreateAsync_WritesEmployeeCreatedAuditEntry()
    {
        var orgId = Guid.NewGuid();
        var currentUser = new FakeCurrentUser { OrganizationId = orgId, UserId = Guid.NewGuid(), Role = UserRole.Owner.ToString() };
        await using var db = TestDbContextFactory.Create(currentUser);
        var branch = new Branch { OrganizationId = orgId, Name = "Main", CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };
        db.Branches.Add(branch);
        await db.SaveChangesAsync();

        var clock = new FakeDateTimeProvider(DateTimeOffset.UtcNow);
        var auditLog = new AuditLogService(db, currentUser, clock);
        var sut = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), clock, auditLog);

        var result = await sut.CreateAsync(
            new CreateEmployeeRequest("Sara Ali", "01012345678", "Pharmacist", UserRole.Employee.ToString(), [branch.Id], null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var entry = Assert.Single(db.AuditLogs);
        Assert.Equal(orgId, entry.OrganizationId);
        Assert.Equal("Employee", entry.EntityType);
        Assert.Equal(result.Value!.EmployeeId, entry.EntityId);
        Assert.Equal("EmployeeCreated", entry.Action);
        Assert.Contains("Sara Ali", entry.AfterJson);
    }

    [Fact]
    public async Task ResetDeviceAsync_WritesDeviceResetAuditEntry_WhenAnActiveDeviceIsUnbound()
    {
        var orgId = Guid.NewGuid();
        var currentUser = new FakeCurrentUser { OrganizationId = orgId, UserId = Guid.NewGuid() };
        await using var db = TestDbContextFactory.Create(currentUser);
        var now = DateTimeOffset.UtcNow;
        var employee = new User
        {
            OrganizationId = orgId,
            FullName = "Omar Said",
            MobileE164 = "+201000000001",
            Role = UserRole.Employee,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Users.Add(employee);
        db.Devices.Add(new Device
        {
            OrganizationId = orgId,
            UserId = employee.Id,
            Platform = "android",
            BoundAt = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();

        var clock = new FakeDateTimeProvider(now.AddMinutes(5));
        var auditLog = new AuditLogService(db, currentUser, clock);
        var sut = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), clock, auditLog);

        var result = await sut.ResetDeviceAsync(employee.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var entry = Assert.Single(db.AuditLogs);
        Assert.Equal("Employee", entry.EntityType);
        Assert.Equal(employee.Id, entry.EntityId);
        Assert.Equal("DeviceReset", entry.Action);
        var unboundDevice = await db.Devices.SingleAsync(d => d.UserId == employee.Id);
        Assert.NotNull(unboundDevice.UnboundAt);
    }

    [Fact]
    public async Task ResetDeviceAsync_WritesNoAuditEntry_WhenNoActiveDeviceExists()
    {
        var orgId = Guid.NewGuid();
        var currentUser = new FakeCurrentUser { OrganizationId = orgId };
        await using var db = TestDbContextFactory.Create(currentUser);
        var now = DateTimeOffset.UtcNow;
        var employee = new User
        {
            OrganizationId = orgId,
            FullName = "No Device",
            MobileE164 = "+201000000002",
            Role = UserRole.Employee,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Users.Add(employee);
        await db.SaveChangesAsync();

        var clock = new FakeDateTimeProvider(now);
        var auditLog = new AuditLogService(db, currentUser, clock);
        var sut = new EmployeeService(db, currentUser, new Argon2PasswordHasher(), clock, auditLog);

        var result = await sut.ResetDeviceAsync(employee.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(db.AuditLogs);
    }
}
