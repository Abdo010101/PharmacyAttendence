using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Application.Common.Interfaces;

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterOwnerAsync(RegisterOwnerRequest request, CancellationToken ct);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken ct);
    Task<Result<AuthResponse>> ActivateInviteAsync(ActivateInviteRequest request, CancellationToken ct);
    Task<Result> LogoutAsync(string refreshToken, CancellationToken ct);
}
