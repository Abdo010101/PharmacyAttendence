namespace PharmacyAttendance.Application.Features.Auth;

public sealed record RegisterOwnerRequest(string FullName, string Mobile, string Password, string OrganizationName, string? Timezone);
public sealed record LoginRequest(string Mobile, string Password, string? DeviceFingerprint, string? Platform);
public sealed record RefreshRequest(string RefreshToken);
public sealed record ActivateInviteRequest(string Mobile, string Code, string Password, string? DeviceFingerprint, string? Platform);

public sealed record AuthUserDto(Guid Id, string FullName, string Mobile, string Role, Guid OrganizationId);
public sealed record AuthResponse(string AccessToken, DateTimeOffset AccessExpiresAtUtc, string RefreshToken, DateTimeOffset RefreshExpiresAtUtc, AuthUserDto User);
