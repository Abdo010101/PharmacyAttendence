using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Tests;

/// <summary>
/// Creates organizations/users/branches directly against the test database and mints
/// access tokens for them, so RBAC/tenant-isolation tests can act as a given user without
/// exercising the registration/login flow.
/// </summary>
public static class TestSeeder
{
    public static async Task<(Organization Org, User Owner)> CreateOrganizationWithOwnerAsync(
        AppDbContext db, string orgName, string ownerMobile)
    {
        var now = DateTimeOffset.UtcNow;
        var org = new Organization { Name = orgName, Timezone = "Africa/Cairo" };
        var owner = new User
        {
            OrganizationId = org.Id,
            FullName = $"{orgName} Owner",
            MobileE164 = ownerMobile,
            Role = UserRole.Owner,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Organizations.Add(org);
        db.Users.Add(owner);
        await db.SaveChangesAsync();
        return (org, owner);
    }

    public static async Task<User> CreateUserAsync(AppDbContext db, Guid organizationId, UserRole role, string mobile)
    {
        var now = DateTimeOffset.UtcNow;
        var user = new User
        {
            OrganizationId = organizationId,
            FullName = $"Test {role}",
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
