using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("owner/register")]
    public async Task<IActionResult> RegisterOwner([FromBody] RegisterOwnerRequest request, CancellationToken ct)
    {
        var result = await authService.RegisterOwnerAsync(request, ct);
        return FromResult(result, created: true);
    }

    [HttpPost("login")]
    [EnableRateLimiting("login-ip")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);
        return FromResult(result);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var result = await authService.RefreshAsync(request, ct);
        return FromResult(result);
    }

    [HttpPost("activate")]
    [EnableRateLimiting("activate-ip")]
    public async Task<IActionResult> Activate([FromBody] ActivateInviteRequest request, CancellationToken ct)
    {
        var result = await authService.ActivateInviteAsync(request, ct);
        return FromResult(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var result = await authService.LogoutAsync(request.RefreshToken, ct);
        return result.IsSuccess ? Ok(new { ok = true }) : FromError(result.Error);
    }

    private IActionResult FromResult<T>(Result<T> result, bool created = false)
    {
        if (result.IsSuccess)
            return created ? StatusCode(StatusCodes.Status201Created, result.Value) : Ok(result.Value);
        return FromError(result.Error);
    }

    private IActionResult FromError(Error error)
    {
        var status = error.Code switch
        {
            "INVALID_CREDENTIALS" => StatusCodes.Status401Unauthorized,
            "ACCOUNT_LOCKED" => StatusCodes.Status423Locked,
            "MOBILE_TAKEN" => StatusCodes.Status409Conflict,
            "DEVICE_NOT_BOUND" => StatusCodes.Status403Forbidden,
            "FORBIDDEN" => StatusCodes.Status403Forbidden,
            "INVALID_REFRESH" => StatusCodes.Status401Unauthorized,
            "RATE_LIMITED" => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status400BadRequest
        };

        return StatusCode(status, new { error = new { code = error.Code, message = error.Message, details = error.Details ?? new { } } });
    }
}
