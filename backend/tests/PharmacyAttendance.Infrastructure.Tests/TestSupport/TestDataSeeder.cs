using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;

namespace PharmacyAttendance.Infrastructure.Tests.TestSupport;

/// <summary>
/// Builds minimal, SRS-independent fixtures (two tenants, one branch each) used across the
/// RBAC/tenant-isolation tests. Writes go through a context with no ICurrentUser so the
/// tenant query filter does not hide the other organization's rows while seeding.
/// </summary>
public static class TestDataSeeder
{
    public static async Task<(Organization OrgA, Organization OrgB, Branch BranchA, Branch BranchB)> SeedTwoOrgsWithBranchesAsync(
        SqliteAppDbContextFixture fixture)
    {
        var now = DateTimeOffset.UtcNow;
        using var db = fixture.CreateContext();

        var orgA = new Organization { Name = "Org A", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        var orgB = new Organization { Name = "Org B", Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };

        var branchA = new Branch { OrganizationId = orgA.Id, Name = "Branch A1", Lat = 30.0m, Lng = 31.0m, RadiusM = 100, Status = BranchStatus.Active, CreatedAtUtc = now, UpdatedAtUtc = now };
        var branchB = new Branch { OrganizationId = orgB.Id, Name = "Branch B1", Lat = 30.1m, Lng = 31.1m, RadiusM = 100, Status = BranchStatus.Active, CreatedAtUtc = now, UpdatedAtUtc = now };

        db.Organizations.AddRange(orgA, orgB);
        db.Branches.AddRange(branchA, branchB);
        await db.SaveChangesAsync();

        return (orgA, orgB, branchA, branchB);
    }

    public static async Task<User> SeedEmployeeAsync(SqliteAppDbContextFixture fixture, Guid organizationId, string mobile, UserRole role = UserRole.Employee)
    {
        var now = DateTimeOffset.UtcNow;
        using var db = fixture.CreateContext();

        var user = new User
        {
            OrganizationId = organizationId,
            FullName = "Seeded Employee",
            MobileE164 = mobile,
            Role = role,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public static async Task SeedActiveDeviceAsync(SqliteAppDbContextFixture fixture, Guid organizationId, Guid userId)
    {
        var now = DateTimeOffset.UtcNow;
        using var db = fixture.CreateContext();

        db.Devices.Add(new Device
        {
            OrganizationId = organizationId,
            UserId = userId,
            Platform = "android",
            DeviceFingerprint = "fp-1",
            BoundAt = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();
    }
}
