using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace PharmacyAttendance.Api.Authorization;

/// <summary>
/// Wraps the default authorization result handler so a failed <see cref="DeviceBoundRequirement"/>
/// produces the SRS §10.1/Appendix A error shape (<c>DEVICE_NOT_BOUND</c>, 403) instead of a bare
/// 403 with no body. Every other authorization outcome (role checks, auth challenges) is left to
/// the default handler unchanged.
/// </summary>
public sealed class SrsAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private const string DeviceNotBoundMessage = "الحساب ده مربوط بموبايل تاني. اطلب من المدير يفك الربط.";
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        var deviceBoundFailed = authorizeResult.Forbidden &&
            (authorizeResult.AuthorizationFailure?.FailedRequirements.OfType<DeviceBoundRequirement>().Any() ?? false);

        if (!deviceBoundFailed)
        {
            await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json";
        var body = new { error = new { code = "DEVICE_NOT_BOUND", message = DeviceNotBoundMessage, details = new { } } };
        await context.Response.WriteAsync(JsonSerializer.Serialize(body));
    }
}
