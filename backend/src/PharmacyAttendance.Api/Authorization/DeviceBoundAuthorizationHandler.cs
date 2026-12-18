using Microsoft.AspNetCore.Authorization;

namespace PharmacyAttendance.Api.Authorization;

/// <summary>
/// Validates the <c>X-Device-Id</c> header against the authenticated token's <c>device_id</c>
/// claim (SRS §10.1). Fails (not throws) on a missing header, a missing claim, or a mismatch -
/// all three map to <c>DEVICE_NOT_BOUND</c> via <see cref="SrsAuthorizationMiddlewareResultHandler"/>.
/// </summary>
public sealed class DeviceBoundAuthorizationHandler(IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<DeviceBoundRequirement>
{
    public const string DeviceIdHeaderName = "X-Device-Id";

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, DeviceBoundRequirement requirement)
    {
        var tokenDeviceId = context.User.FindFirst("device_id")?.Value;
        var headerDeviceId = httpContextAccessor.HttpContext?.Request.Headers[DeviceIdHeaderName].ToString();

        if (!string.IsNullOrWhiteSpace(tokenDeviceId) &&
            !string.IsNullOrWhiteSpace(headerDeviceId) &&
            string.Equals(tokenDeviceId, headerDeviceId, StringComparison.OrdinalIgnoreCase))
        {
            context.Succeed(requirement);
        }

        // Leave the requirement pending (rather than calling context.Fail) on a mismatch: that
        // keeps it out of context.FailureReasons and in context.PendingRequirements instead, so
        // AuthorizationFailure.FailedRequirements still names DeviceBoundRequirement for
        // SrsAuthorizationMiddlewareResultHandler to key off, and other policy requirements
        // (e.g. role checks) are still evaluated independently.
        return Task.CompletedTask;
    }
}
