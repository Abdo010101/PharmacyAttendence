using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Api.Controllers;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests.Features;

/// <summary>
/// GET /me contract alignment to SRS §10.2 (FR-GEN-002): "Profile, roles, branches, settings snapshot."
/// Exercises MeController directly against a real AppDbContext over an in-memory SQLite connection -
/// no ASP.NET Core host, no Hangfire, no live Postgres.
/// </summary>
public sealed class MeControllerTests
{
    private sealed class FakeCurrentUser(Guid userId, Guid organizationId, string role) : ICurrentUser
    {
        public Guid? UserId => userId;
        public Guid? OrganizationId => organizationId;
        public string? Role => role;
        public Guid? DeviceId => null;
        public bool IsAuthenticated => true;
    }

    [Fact]
    public async Task Me_Returns_AssignedBranches_And_SettingsSnapshot_For_Employee()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;

        var now = DateTimeOffset.UtcNow;
        var org = new Organization { Name = "Org", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        var branch = new Branch { OrganizationId = org.Id, Name = "Main Branch", Lat = 30.05m, Lng = 31.25m, RadiusM = 100, Status = BranchStatus.Active, CreatedAtUtc = now, UpdatedAtUtc = now };
        var employee = new User { OrganizationId = org.Id, FullName = "Employee", MobileE164 = "+201000000001", Role = UserRole.Employee, Status = UserStatus.Active, CreatedAtUtc = now, UpdatedAtUtc = now };
        var orgId = org.Id;
        var branchId = branch.Id;
        var employeeId = employee.Id;

        await using (var seedDb = new AppDbContext(options))
        {
            await seedDb.Database.EnsureCreatedAsync();

            seedDb.Organizations.Add(org);
            seedDb.OrganizationSettings.Add(new OrganizationSettings { OrganizationId = orgId, CreatedAtUtc = now, UpdatedAtUtc = now });
            seedDb.Branches.Add(branch);
            seedDb.Users.Add(employee);
            seedDb.EmployeeBranches.Add(new EmployeeBranch { OrganizationId = orgId, UserId = employeeId, BranchId = branchId, IsManager = false, CreatedAtUtc = now, UpdatedAtUtc = now });

            await seedDb.SaveChangesAsync();
        }

        await using var db = new AppDbContext(options, new FakeCurrentUser(employeeId, orgId, "Employee"));
        var controller = new MeController(new FakeCurrentUser(employeeId, orgId, "Employee"), db);

        var result = Assert.IsType<OkObjectResult>(await controller.Get(CancellationToken.None));
        using var body = JsonDocument.Parse(JsonSerializer.Serialize(result.Value));
        var root = body.RootElement;

        Assert.Equal("Employee", root.GetProperty("role").GetString());

        var branches = root.GetProperty("branches");
        Assert.Equal(1, branches.GetArrayLength());
        Assert.Equal(branchId, branches[0].GetProperty("id").GetGuid());
        Assert.False(branches[0].GetProperty("isManager").GetBoolean());

        var settings = root.GetProperty("settings");
        Assert.Equal(75, settings.GetProperty("maxFixAccuracyM").GetInt32());
        Assert.Equal(20, settings.GetProperty("hysteresisM").GetInt32());
        Assert.Equal(3, settings.GetProperty("exitGraceMinutes").GetInt32());
    }

    [Fact]
    public async Task Me_Returns_EmptyBranches_For_Owner_With_No_Assignments()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;

        var now = DateTimeOffset.UtcNow;
        var org = new Organization { Name = "Org", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        var owner = new User { OrganizationId = org.Id, FullName = "Owner", MobileE164 = "+201000000002", Role = UserRole.Owner, Status = UserStatus.Active, CreatedAtUtc = now, UpdatedAtUtc = now };
        var orgId = org.Id;
        var ownerId = owner.Id;

        await using (var seedDb = new AppDbContext(options))
        {
            await seedDb.Database.EnsureCreatedAsync();

            seedDb.Organizations.Add(org);
            seedDb.OrganizationSettings.Add(new OrganizationSettings { OrganizationId = orgId, CreatedAtUtc = now, UpdatedAtUtc = now });
            seedDb.Users.Add(owner);

            await seedDb.SaveChangesAsync();
        }

        await using var db = new AppDbContext(options, new FakeCurrentUser(ownerId, orgId, "Owner"));
        var controller = new MeController(new FakeCurrentUser(ownerId, orgId, "Owner"), db);

        var result = Assert.IsType<OkObjectResult>(await controller.Get(CancellationToken.None));
        using var body = JsonDocument.Parse(JsonSerializer.Serialize(result.Value));
        var root = body.RootElement;

        Assert.Equal("Owner", root.GetProperty("role").GetString());
        Assert.Equal(0, root.GetProperty("branches").GetArrayLength());
        Assert.True(root.TryGetProperty("settings", out _));
    }
}
