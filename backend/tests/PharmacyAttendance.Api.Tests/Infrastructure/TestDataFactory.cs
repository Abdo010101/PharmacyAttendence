using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests.Infrastructure;

// Seeds organizations/users/branches directly via the DbContext (bypassing the
// HTTP auth flow, which is covered by its own tests) so each RBAC/tenant test
// can set up exactly the cross-org state it needs.
public static class TestDataFactory
{
    public static async Task<(Organization Org, User Owner)> CreateOrgWithOwnerAsync(AppDbContext db, string orgName, string mobile)
    {
        var now = DateTimeOffset.UtcNow;
        var org = new Organization { Name = orgName, Timezone = "Africa/Cairo", CreatedAtUtc = now, UpdatedAtUtc = now };
        db.Organizations.Add(org);

        var owner = new User
        {
            OrganizationId = org.Id,
            FullName = "Test Owner",
            MobileE164 = mobile,
            Role = UserRole.Owner,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Users.Add(owner);

        await db.SaveChangesAsync();
        return (org, owner);
    }

    public static async Task<User> CreateEmployeeAsync(AppDbContext db, Guid organizationId, string mobile)
    {
        var now = DateTimeOffset.UtcNow;
        var employee = new User
        {
            OrganizationId = organizationId,
            FullName = "Test Employee",
            MobileE164 = mobile,
            Role = UserRole.Employee,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Users.Add(employee);
        await db.SaveChangesAsync();
        return employee;
    }

    public static async Task<Branch> CreateBranchAsync(AppDbContext db, Guid organizationId, string name)
    {
        var now = DateTimeOffset.UtcNow;
        var branch = new Branch
        {
            OrganizationId = organizationId,
            Name = name,
            Lat = 30.0444m,
            Lng = 31.2357m,
            RadiusM = 100,
            Status = BranchStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.Branches.Add(branch);
        await db.SaveChangesAsync();
        return branch;
    }

    public static string IssueAccessToken(IJwtTokenService jwtTokenService, User user) =>
        jwtTokenService.GenerateTokenPair(user, deviceId: null).AccessToken;
}
