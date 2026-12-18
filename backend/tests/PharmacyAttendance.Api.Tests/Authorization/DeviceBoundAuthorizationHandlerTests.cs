using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using PharmacyAttendance.Api.Authorization;

namespace PharmacyAttendance.Api.Tests.Authorization;

/// <summary>
/// SRS §10.1: attendance-role (Employee/Manager) requests must send <c>X-Device-Id</c> and it
/// must match the token's bound device, or the request is rejected (DEVICE_NOT_BOUND, 403 -
/// see <see cref="SrsAuthorizationMiddlewareResultHandlerTests"/> for the response shape).
/// </summary>
public sealed class DeviceBoundAuthorizationHandlerTests
{
    private static async Task<bool> SucceedsAsync(string? tokenDeviceId, string? headerDeviceId)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, "Employee") };
        if (tokenDeviceId is not null)
            claims.Add(new Claim("device_id", tokenDeviceId));
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

        var httpContext = new DefaultHttpContext();
        if (headerDeviceId is not null)
            httpContext.Request.Headers[DeviceBoundAuthorizationHandler.DeviceIdHeaderName] = headerDeviceId;

        var handler = new DeviceBoundAuthorizationHandler(new HttpContextAccessor { HttpContext = httpContext });
        var context = new AuthorizationHandlerContext([new DeviceBoundRequirement()], user, resource: null);

        await handler.HandleAsync(context);

        return context.HasSucceeded;
    }

    [Fact]
    public async Task Succeeds_WhenHeaderMatchesTokenDeviceId()
    {
        var deviceId = Guid.NewGuid().ToString();
        Assert.True(await SucceedsAsync(deviceId, deviceId));
    }

    [Fact]
    public async Task Fails_WhenHeaderIsMissing()
    {
        Assert.False(await SucceedsAsync(Guid.NewGuid().ToString(), headerDeviceId: null));
    }

    [Fact]
    public async Task Fails_WhenHeaderDoesNotMatchTokenDeviceId()
    {
        Assert.False(await SucceedsAsync(Guid.NewGuid().ToString(), Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task Fails_WhenTokenHasNoDeviceIdClaim()
    {
        Assert.False(await SucceedsAsync(tokenDeviceId: null, Guid.NewGuid().ToString()));
    }
}
