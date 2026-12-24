using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Controllers;

/// <summary>
/// GET /me per SRS §10.2 (FR-GEN-002): "Profile, roles, branches, settings snapshot."
/// </summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
public sealed class MeController(ICurrentUser currentUser, AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        if (currentUser.UserId is null) return Unauthorized();

        var user = await db.Users
            .AsNoTracking()
            .Where(x => x.Id == currentUser.UserId)
            .Select(x => new
            {
                id = x.Id,
                fullName = x.FullName,
                mobile = x.MobileE164,
                role = x.Role.ToString(),
                organizationId = x.OrganizationId,
                status = x.Status.ToString(),
                language = x.Language,
                consentVersion = x.ConsentVersion,
                consentAt = x.ConsentAt
            })
            .FirstOrDefaultAsync(ct);

        if (user is null)
            return NotFound(new { error = new { code = "NOT_FOUND", message = "Not found.", details = new { } } });

        // FR-GEN-002: "assigned branches (read-only for employees)" - Owner/Manager manage
        // branches directly via GET /branches, so this is only populated for employee assignments.
        var branches = await db.EmployeeBranches
            .AsNoTracking()
            .Where(x => x.UserId == currentUser.UserId)
            .Select(x => new
            {
                id = x.Branch!.Id,
                name = x.Branch.Name,
                radiusM = x.Branch.RadiusM,
                status = x.Branch.Status.ToString(),
                isManager = x.IsManager
            })
            .ToListAsync(ct);

        var settings = await db.OrganizationSettings
            .AsNoTracking()
            .Where(x => x.OrganizationId == user.organizationId)
            .Select(x => new
            {
                maxFixAccuracyM = x.MaxFixAccuracyM,
                hysteresisM = x.HysteresisM,
                exitGraceMinutes = x.ExitGraceMinutes,
                autoCheckoutAfterOutsideMinutes = x.AutoCheckoutAfterOutsideMinutes,
                maxSessionHours = x.MaxSessionHours,
                permittedExitCountsAsWorked = x.PermittedExitCountsAsWorked,
                notifyUnpermittedExit = x.NotifyUnpermittedExit,
                notifyCheckIn = x.NotifyCheckIn,
                maxExitPermissionMinutes = x.MaxExitPermissionMinutes,
                retroRequestHours = x.RetroRequestHours,
                lateToleranceMinutes = x.LateToleranceMinutes,
                androidFixIntervalS = x.AndroidFixIntervalS,
                quietHoursStart = x.QuietHoursStart,
                quietHoursEnd = x.QuietHoursEnd
            })
            .FirstOrDefaultAsync(ct);

        return Ok(new
        {
            user.id,
            user.fullName,
            user.mobile,
            user.role,
            user.organizationId,
            user.status,
            user.language,
            user.consentVersion,
            user.consentAt,
            branches,
            settings
        });
    }
}
