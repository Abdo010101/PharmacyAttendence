using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Api.Controllers;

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

        return user is null ? NotFound(new { error = new { code = "NOT_FOUND", message = "Not found.", details = new { } } }) : Ok(user);
    }
}
