using System.Security.Claims;
using PharmacyAttendance.Application.Common.Interfaces;

namespace PharmacyAttendance.Api.Services;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid? UserId => TryGetGuid(ClaimTypes.NameIdentifier) ?? TryGetGuid("sub");
    public Guid? OrganizationId => TryGetGuid("org_id");
    public string? Role => User?.FindFirstValue(ClaimTypes.Role);
    public Guid? DeviceId => TryGetGuid("device_id");
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;
    public string? IpAddress => httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString();

    private Guid? TryGetGuid(string type)
    {
        var value = User?.FindFirstValue(type);
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
