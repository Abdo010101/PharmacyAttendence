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

        // FR-EMP-001: a Manager is limited to their own branches when assigning an employee.
        // NFR-SEC-003: Manager gets 403 outside their branches.
        if (currentUser.Role == UserRole.Manager.ToString())
        {
            var managerBranchIds = await db.EmployeeBranches.AsNoTracking()
                .Where(x => x.UserId == currentUser.UserId!.Value)
                .Select(x => x.BranchId)
                .ToListAsync(ct);

            if (branchIds.Any(id => !managerBranchIds.Contains(id)))
                return Result.Failure<InviteCodeResponse>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));
        }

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
