using Microsoft.IdentityModel.Tokens;
using PharmacyAttendance.Domain.Entities;

namespace PharmacyAttendance.Application.Common.Interfaces;

public sealed record TokenPair(string AccessToken, DateTimeOffset AccessExpiresAtUtc, string RefreshToken, DateTimeOffset RefreshExpiresAtUtc);

public interface IJwtTokenService
{
    TokenPair GenerateTokenPair(User user, Guid? deviceId);
    string HashToken(string token);
    TokenValidationParameters GetValidationParameters();
}
