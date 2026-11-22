using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Domain.Entities;

namespace PharmacyAttendance.Infrastructure.Services;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _config;
    private readonly RSA _rsa;
    private readonly RsaSecurityKey _signingKey;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _accessMinutes;
    private readonly int _refreshDays;

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
        _issuer = config["Jwt:Issuer"] ?? "PharmacyAttendance";
        _audience = config["Jwt:Audience"] ?? "PharmacyAttendance.Mobile";
        _accessMinutes = int.TryParse(config["Jwt:AccessTokenMinutes"], out var m) ? m : 15;
        _refreshDays = int.TryParse(config["Jwt:RefreshTokenDays"], out var d) ? d : 30;

        _rsa = RSA.Create(2048);
        var privateKey = config["Jwt:RsaPrivateKeyPem"];
        if (!string.IsNullOrWhiteSpace(privateKey))
        {
            _rsa.ImportFromPem(privateKey);
        }
        // else dev ephemeral key - tokens invalid after restart; OK for bootstrap

        _signingKey = new RsaSecurityKey(_rsa) { KeyId = "pharmacy-attendance-key-1" };
    }

    public TokenPair GenerateTokenPair(User user, Guid? deviceId)
    {
        var now = DateTimeOffset.UtcNow;
        var accessExpires = now.AddMinutes(_accessMinutes);
        var refreshExpires = now.AddDays(_refreshDays);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("org_id", user.OrganizationId.ToString()),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("mobile", user.MobileE164)
        };
        if (deviceId.HasValue)
            claims.Add(new Claim("device_id", deviceId.Value.ToString()));

        var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.RsaSha256);
        var jwt = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: accessExpires.UtcDateTime,
            signingCredentials: creds);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        return new TokenPair(accessToken, accessExpires, refreshToken, refreshExpires);
    }

    public string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }

    public TokenValidationParameters GetValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = _issuer,
        ValidateAudience = true,
        ValidAudience = _audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = _signingKey,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
}
