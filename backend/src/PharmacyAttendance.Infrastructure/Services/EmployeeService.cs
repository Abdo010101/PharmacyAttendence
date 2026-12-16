using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Application.Features.Employees;
using PharmacyAttendance.Domain.Common;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Infrastructure.Services;

public sealed class EmployeeService(AppDbContext db, ICurrentUser currentUser, IPasswordHasher passwordHasher, IDateTimeProvider clock) : IEmployeeService
{
    public async Task<Result<InviteCodeResponse>> CreateAsync(CreateEmployeeRequest request, CancellationToken ct)
    {
        if (currentUser.OrganizationId is null || currentUser.UserId is null)
            return Result.Failure<InviteCodeResponse>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var orgId = currentUser.OrganizationId.Value;
        var role = ParseRole(request.Role);
        if (role is null || role == UserRole.Owner)
            return Result.Failure<InviteCodeResponse>(new Error("VALIDATION_ERROR", "Invalid role."));

        if (currentUser.Role == UserRole.Manager.ToString() && role == UserRole.Manager)
            return Result.Failure<InviteCodeResponse>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var mobile = NormalizeMobile(request.Mobile);
        if (string.IsNullOrWhiteSpace(mobile))
            return Result.Failure<InviteCodeResponse>(new Error("VALIDATION_ERROR", "Invalid mobile number."));

        if (await db.Users.AnyAsync(x => x.MobileE164 == mobile, ct))
            return Result.Failure<InviteCodeResponse>(new Error("MOBILE_TAKEN", "رقم الموبايل ده متسجل قبل كده"));

        var branchIds = request.BranchIds.Distinct().ToArray();
        if (branchIds.Length == 0)
            return Result.Failure<InviteCodeResponse>(new Error("VALIDATION_ERROR", "At least one branch is required."));

        var validBranchCount = await db.Branches.CountAsync(x => branchIds.Contains(x.Id) && x.OrganizationId == orgId, ct);
        if (validBranchCount != branchIds.Length)
            return Result.Failure<InviteCodeResponse>(new Error("NOT_FOUND", "مش لاقيين البيانات دي."));

        var now = clock.UtcNow;
        var inviteCode = GenerateInviteCode();
        var user = new User
        {
            OrganizationId = orgId,
            FullName = request.FullName.Trim(),
            MobileE164 = mobile,
            JobTitle = request.JobTitle?.Trim(),
            Role = role.Value,
            Status = UserStatus.Invited,
            InviteCodeHash = passwordHasher.Hash(inviteCode),
            InviteExpiresAt = now.AddDays(7),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Users.Add(user);
        foreach (var branchId in branchIds)
        {
            db.EmployeeBranches.Add(new EmployeeBranch
            {
                OrganizationId = orgId,
                UserId = user.Id,
                BranchId = branchId,
                IsManager = role == UserRole.Manager && (request.ManagedBranchIds?.Contains(branchId) ?? false),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        }

        await db.SaveChangesAsync(ct);
        return Result.Success(new InviteCodeResponse(user.Id, inviteCode, user.InviteExpiresAt.Value));
    }

    public async Task<Result<IReadOnlyList<EmployeeDto>>> ListAsync(EmployeeListQuery query, CancellationToken ct)
    {
        if (currentUser.OrganizationId is null)
            return Result.Failure<IReadOnlyList<EmployeeDto>>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var employeesQuery = db.Users.AsNoTracking().Include(x => x.EmployeeBranches).AsQueryable();

        if (currentUser.Role == UserRole.Manager.ToString())
        {
            if (currentUser.UserId is null)
                return Result.Failure<IReadOnlyList<EmployeeDto>>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

            var managerBranchIds = await db.EmployeeBranches.AsNoTracking()
                .Where(x => x.UserId == currentUser.UserId)
                .Select(x => x.BranchId)
                .ToListAsync(ct);
            employeesQuery = employeesQuery.Where(x => x.EmployeeBranches.Any(eb => managerBranchIds.Contains(eb.BranchId)));
        }

        if (query.BranchId is Guid branchId)
            employeesQuery = employeesQuery.Where(x => x.EmployeeBranches.Any(eb => eb.BranchId == branchId));

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<UserStatus>(query.Status, true, out var status))
            employeesQuery = employeesQuery.Where(x => x.Status == status);

        if (!string.IsNullOrWhiteSpace(query.Search))
            employeesQuery = employeesQuery.Where(x => x.FullName.Contains(query.Search));

        var items = await employeesQuery.OrderBy(x => x.FullName).ToListAsync(ct);
        return Result.Success<IReadOnlyList<EmployeeDto>>(items.Select(ToDto).ToList());
    }

    public async Task<Result<EmployeeDto>> GetByIdAsync(Guid id, CancellationToken ct)
    {
        if (currentUser.OrganizationId is null)
            return Result.Failure<EmployeeDto>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var user = await db.Users.AsNoTracking().Include(x => x.EmployeeBranches).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (user is null || !await IsAccessibleToCallerAsync(user, ct))
            return Result.Failure<EmployeeDto>(new Error("NOT_FOUND", "مش لاقيين البيانات دي."));

        return Result.Success(ToDto(user));
    }

    public async Task<Result<EmployeeDto>> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken ct)
    {
        if (currentUser.OrganizationId is null || currentUser.UserId is null)
            return Result.Failure<EmployeeDto>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var orgId = currentUser.OrganizationId.Value;
        var role = ParseRole(request.Role);
        if (role is null || role == UserRole.Owner)
            return Result.Failure<EmployeeDto>(new Error("VALIDATION_ERROR", "Invalid role."));

        var user = await db.Users.Include(x => x.EmployeeBranches).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (user is null || !await IsAccessibleToCallerAsync(user, ct))
            return Result.Failure<EmployeeDto>(new Error("NOT_FOUND", "مش لاقيين البيانات دي."));

        var isManagerCaller = currentUser.Role == UserRole.Manager.ToString();
        if (isManagerCaller && (role == UserRole.Manager || user.Role == UserRole.Manager))
            return Result.Failure<EmployeeDto>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var mobile = NormalizeMobile(request.Mobile);
        if (string.IsNullOrWhiteSpace(mobile))
            return Result.Failure<EmployeeDto>(new Error("VALIDATION_ERROR", "Invalid mobile number."));

        if (!string.Equals(mobile, user.MobileE164, StringComparison.Ordinal) &&
            await db.Users.AnyAsync(x => x.MobileE164 == mobile && x.Id != id, ct))
            return Result.Failure<EmployeeDto>(new Error("MOBILE_TAKEN", "رقم الموبايل ده متسجل قبل كده"));

        var branchIds = request.BranchIds.Distinct().ToArray();
        if (branchIds.Length == 0)
            return Result.Failure<EmployeeDto>(new Error("VALIDATION_ERROR", "At least one branch is required."));

        var validBranchCount = await db.Branches.CountAsync(x => branchIds.Contains(x.Id) && x.OrganizationId == orgId, ct);
        if (validBranchCount != branchIds.Length)
            return Result.Failure<EmployeeDto>(new Error("NOT_FOUND", "مش لاقيين البيانات دي."));

        var now = clock.UtcNow;
        user.FullName = request.FullName.Trim();
        user.MobileE164 = mobile;
        user.JobTitle = request.JobTitle?.Trim();
        user.Role = role.Value;
        user.UpdatedAtUtc = now;

        db.EmployeeBranches.RemoveRange(user.EmployeeBranches);
        foreach (var branchId in branchIds)
        {
            db.EmployeeBranches.Add(new EmployeeBranch
            {
                OrganizationId = orgId,
                UserId = user.Id,
                BranchId = branchId,
                IsManager = role == UserRole.Manager && (request.ManagedBranchIds?.Contains(branchId) ?? false),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        }

        await db.SaveChangesAsync(ct);
        return Result.Success(new EmployeeDto(user.Id, user.FullName, user.MobileE164, user.JobTitle, user.Role.ToString(), user.Status.ToString(), branchIds));
    }

    public async Task<Result> DeactivateAsync(Guid id, CancellationToken ct)
    {
        if (currentUser.OrganizationId is null)
            return Result.Failure(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var user = await db.Users.Include(x => x.Devices).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (user is null)
            return Result.Failure(new Error("NOT_FOUND", "مش لاقيين البيانات دي."));

        var now = clock.UtcNow;

        // FR-EMP-002: deactivating revokes the employee's refresh tokens and unbinds their device.
        // Force-closing an open attendance session (close reason DEACTIVATED) isn't applicable yet -
        // no session entity exists until the attendance engine (P2, §6) is built.
        user.Status = UserStatus.Inactive;
        user.UpdatedAtUtc = now;

        foreach (var device in user.Devices.Where(d => d.UnboundAt == null))
        {
            device.UnboundAt = now;
            device.UpdatedAtUtc = now;
        }

        var activeTokens = await db.RefreshTokens.Where(x => x.UserId == id && x.RevokedAt == null).ToListAsync(ct);
        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
            token.UpdatedAtUtc = now;
        }

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private async Task<bool> IsAccessibleToCallerAsync(User employee, CancellationToken ct)
    {
        if (currentUser.Role != UserRole.Manager.ToString())
            return true; // owner; the AttendanceRole/ManagerOrOwner controller policies already gate who gets this far

        if (currentUser.UserId is null)
            return false;

        var employeeBranchIds = employee.EmployeeBranches.Select(b => b.BranchId).ToList();
        if (employeeBranchIds.Count == 0)
            return false;

        return await db.EmployeeBranches.AsNoTracking()
            .AnyAsync(x => x.UserId == currentUser.UserId && employeeBranchIds.Contains(x.BranchId), ct);
    }

    private static EmployeeDto ToDto(User u) => new(
        u.Id, u.FullName, u.MobileE164, u.JobTitle, u.Role.ToString(), u.Status.ToString(),
        u.EmployeeBranches.Select(b => b.BranchId).ToArray());

    public async Task<Result> ResetDeviceAsync(Guid employeeId, CancellationToken ct)
    {
        if (currentUser.OrganizationId is null)
            return Result.Failure(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var user = await db.Users.Include(x => x.Devices).FirstOrDefaultAsync(x => x.Id == employeeId, ct);
        if (user is null)
            return Result.Failure(new Error("NOT_FOUND", "مش لاقيين البيانات دي."));

        var now = clock.UtcNow;
        foreach (var device in user.Devices.Where(d => d.UnboundAt == null))
        {
            device.UnboundAt = now;
            device.UpdatedAtUtc = now;
        }

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static UserRole? ParseRole(string role) =>
        Enum.TryParse<UserRole>(role, true, out var parsed) ? parsed : null;

    private static string GenerateInviteCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var bytes = RandomNumberGenerator.GetBytes(6);
        return new string(bytes.Select(b => chars[b % chars.Length]).ToArray());
    }

    private static string NormalizeMobile(string mobile)
    {
        var digits = new string((mobile ?? "").Where(char.IsDigit).ToArray());
        if (digits.StartsWith("0")) digits = "20" + digits[1..];
        if (digits.StartsWith("20")) return "+" + digits;
        if (digits.Length > 0) return "+" + digits;
        return string.Empty;
    }
}
