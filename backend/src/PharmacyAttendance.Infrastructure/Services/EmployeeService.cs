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

    public async Task<Result<IReadOnlyList<WeeklyScheduleEntryDto>>> SetScheduleAsync(Guid employeeId, SetWeeklyScheduleRequest request, CancellationToken ct)
    {
        if (currentUser.OrganizationId is null)
            return Result.Failure<IReadOnlyList<WeeklyScheduleEntryDto>>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var orgId = currentUser.OrganizationId.Value;
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == employeeId, ct);
        if (user is null)
            return Result.Failure<IReadOnlyList<WeeklyScheduleEntryDto>>(new Error("NOT_FOUND", "مش لاقيين البيانات دي."));

        if (user.Role == UserRole.Owner)
            return Result.Failure<IReadOnlyList<WeeklyScheduleEntryDto>>(new Error("VALIDATION_ERROR", "Cannot set a weekly schedule for an Owner."));

        var days = request.Days?.ToArray() ?? [];
        if (days.Length != 7 || days.Select(d => d.Weekday).Distinct().Count() != 7 || days.Any(d => d.Weekday is < 0 or > 6))
            return Result.Failure<IReadOnlyList<WeeklyScheduleEntryDto>>(new Error("VALIDATION_ERROR", "Schedule must include exactly one entry for each day of the week."));

        foreach (var day in days)
        {
            if (day.IsDayOff)
            {
                if (day.ShiftStart is not null || day.ShiftEnd is not null || day.BranchId is not null)
                    return Result.Failure<IReadOnlyList<WeeklyScheduleEntryDto>>(new Error("VALIDATION_ERROR", "A day off cannot have a shift or branch."));
            }
            else if (day.ShiftStart is null || day.ShiftEnd is null || day.BranchId is null || day.ShiftStart == day.ShiftEnd)
            {
                return Result.Failure<IReadOnlyList<WeeklyScheduleEntryDto>>(new Error("VALIDATION_ERROR", "A working day requires a shift start, shift end and branch."));
            }
        }

        var shiftBranchIds = days.Where(d => !d.IsDayOff).Select(d => d.BranchId!.Value).Distinct().ToArray();
        if (shiftBranchIds.Length > 0)
        {
            var assignedBranchIds = await db.EmployeeBranches
                .Where(x => x.UserId == employeeId && x.OrganizationId == orgId)
                .Select(x => x.BranchId)
                .ToListAsync(ct);
            if (shiftBranchIds.Except(assignedBranchIds).Any())
                return Result.Failure<IReadOnlyList<WeeklyScheduleEntryDto>>(new Error("NOT_FOUND", "مش لاقيين البيانات دي."));
        }

        var existing = await db.EmployeeScheduleEntries.Where(x => x.UserId == employeeId).ToListAsync(ct);
        db.EmployeeScheduleEntries.RemoveRange(existing);

        var now = clock.UtcNow;
        var entries = days.Select(day => new EmployeeScheduleEntry
        {
            OrganizationId = orgId,
            UserId = employeeId,
            Weekday = (Weekday)day.Weekday,
            IsDayOff = day.IsDayOff,
            ShiftStart = day.ShiftStart,
            ShiftEnd = day.ShiftEnd,
            BranchId = day.BranchId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        }).ToList();
        db.EmployeeScheduleEntries.AddRange(entries);

        await db.SaveChangesAsync(ct);

        IReadOnlyList<WeeklyScheduleEntryDto> result = entries
            .OrderBy(x => x.Weekday)
            .Select(x => new WeeklyScheduleEntryDto((int)x.Weekday, x.IsDayOff, x.ShiftStart, x.ShiftEnd, x.BranchId))
            .ToList();
        return Result.Success(result);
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
