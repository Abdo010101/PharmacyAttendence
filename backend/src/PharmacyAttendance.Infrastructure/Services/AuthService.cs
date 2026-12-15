using Microsoft.EntityFrameworkCore;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Domain.Common;
using PharmacyAttendance.Domain.Entities;
using PharmacyAttendance.Domain.Enums;
using PharmacyAttendance.Infrastructure.Persistence;

namespace PharmacyAttendance.Infrastructure.Services;

public sealed class AuthService(
    AppDbContext db,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService,
    IDateTimeProvider clock,
    IRateLimiter rateLimiter) : IAuthService
{
    private static readonly Error RateLimited = new("RATE_LIMITED", "محاولات كتير. جرب تاني بعد شوية.");


    public async Task<Result<AuthResponse>> RegisterOwnerAsync(RegisterOwnerRequest request, CancellationToken ct)
    {
        var mobile = NormalizeMobile(request.Mobile);
        if (string.IsNullOrWhiteSpace(mobile))
            return Result.Failure<AuthResponse>(new Error("INVALID_MOBILE", "Invalid mobile number."));

        if (await db.Users.AnyAsync(x => x.MobileE164 == mobile, ct))
            return Result.Failure<AuthResponse>(new Error("MOBILE_TAKEN", "رقم الموبايل ده متسجل قبل كده"));

        if (!IsValidPassword(request.Password))
            return Result.Failure<AuthResponse>(new Error("WEAK_PASSWORD", "Password must be at least 8 characters and contain a letter and a digit."));

        var now = clock.UtcNow;
        var org = new Organization
        {
            Name = request.OrganizationName.Trim(),
            Timezone = string.IsNullOrWhiteSpace(request.Timezone) ? "Africa/Cairo" : request.Timezone.Trim(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        var settings = new OrganizationSettings
        {
            OrganizationId = org.Id,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        var owner = new User
        {
            OrganizationId = org.Id,
            FullName = request.FullName.Trim(),
            MobileE164 = mobile,
            PasswordHash = passwordHasher.Hash(request.Password),
            Role = UserRole.Owner,
            Status = UserStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Organizations.Add(org);
        db.OrganizationSettings.Add(settings);
        db.Users.Add(owner);

        var pair = jwtTokenService.GenerateTokenPair(owner, null);
        db.RefreshTokens.Add(CreateRefreshToken(owner, null, pair, now));
        await db.SaveChangesAsync(ct);

        return Result.Success(ToAuthResponse(owner, pair));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var mobile = NormalizeMobile(request.Mobile);

        // NFR-SEC-006: 5 login attempts / 15 min per mobile, independent of the
        // per-IP limit (enforced in the API layer) and the AC2 failed-attempt lockout below.
        if (!rateLimiter.TryAcquire($"login:{mobile}", 5, TimeSpan.FromMinutes(15)))
            return Result.Failure<AuthResponse>(RateLimited);

        var user = await db.Users.Include(x => x.Devices).FirstOrDefaultAsync(x => x.MobileE164 == mobile, ct);
        if (user is null || string.IsNullOrWhiteSpace(user.PasswordHash))
            return Result.Failure<AuthResponse>(new Error("INVALID_CREDENTIALS", "رقم الموبايل أو كلمة السر غلط"));

        var now = clock.UtcNow;
        if (user.LockedUntil.HasValue && user.LockedUntil > now)
        {
            var minutes = Math.Max(1, (int)Math.Ceiling((user.LockedUntil.Value - now).TotalMinutes));
            return Result.Failure<AuthResponse>(new Error("ACCOUNT_LOCKED", $"محاولات كتير غلط. جرب تاني بعد {minutes} دقيقة.", new { minutes }));
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= 5)
            {
                user.LockedUntil = now.AddMinutes(15);
                user.FailedLoginCount = 0;
            }
            user.UpdatedAtUtc = now;
            await db.SaveChangesAsync(ct);
            return Result.Failure<AuthResponse>(new Error("INVALID_CREDENTIALS", "رقم الموبايل أو كلمة السر غلط"));
        }

        if (user.Status != UserStatus.Active)
            return Result.Failure<AuthResponse>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        Guid? deviceId = null;
        if (user.Role != UserRole.Owner)
        {
            var activeDevice = user.Devices.FirstOrDefault(d => d.UnboundAt == null);
            if (activeDevice is null)
            {
                if (string.IsNullOrWhiteSpace(request.DeviceFingerprint) || string.IsNullOrWhiteSpace(request.Platform))
                    return Result.Failure<AuthResponse>(new Error("DEVICE_NOT_BOUND", "الحساب ده مربوط بموبايل تاني. اطلب من المدير يفك الربط."));

                activeDevice = new Device
                {
                    OrganizationId = user.OrganizationId,
                    UserId = user.Id,
                    Platform = request.Platform.ToLowerInvariant(),
                    DeviceFingerprint = request.DeviceFingerprint,
                    BoundAt = now,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                };
                db.Devices.Add(activeDevice);
                await db.SaveChangesAsync(ct);
            }
            else if (!string.IsNullOrWhiteSpace(request.DeviceFingerprint) && activeDevice.DeviceFingerprint != request.DeviceFingerprint)
            {
                return Result.Failure<AuthResponse>(new Error("DEVICE_NOT_BOUND", "الحساب ده مربوط بموبايل تاني. اطلب من المدير يفك الربط."));
            }
            deviceId = activeDevice.Id;
        }

        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        user.UpdatedAtUtc = now;

        var pair = jwtTokenService.GenerateTokenPair(user, deviceId);
        db.RefreshTokens.Add(CreateRefreshToken(user, deviceId, pair, now));
        await db.SaveChangesAsync(ct);

        return Result.Success(ToAuthResponse(user, pair));
    }

    public async Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Result.Failure<AuthResponse>(new Error("INVALID_REFRESH", "Invalid refresh token."));

        var now = clock.UtcNow;
        var hash = jwtTokenService.HashToken(request.RefreshToken);
        var token = await db.RefreshTokens.Include(x => x.User).FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (token is null || token.User is null)
            return Result.Failure<AuthResponse>(new Error("INVALID_REFRESH", "Invalid refresh token."));

        if (token.RevokedAt != null)
        {
            // Reuse detection: revoke all tokens in family/user
            var familyTokens = await db.RefreshTokens.Where(x => x.UserId == token.UserId && x.FamilyId == token.FamilyId && x.RevokedAt == null).ToListAsync(ct);
            foreach (var t in familyTokens) t.RevokedAt = now;
            await db.SaveChangesAsync(ct);
            return Result.Failure<AuthResponse>(new Error("INVALID_REFRESH", "Invalid refresh token."));
        }

        if (token.ExpiresAt <= now)
            return Result.Failure<AuthResponse>(new Error("INVALID_REFRESH", "Invalid refresh token."));

        var user = token.User;
        if (user.Status != UserStatus.Active)
            return Result.Failure<AuthResponse>(new Error("FORBIDDEN", "مش مسموحلك تعمل ده."));

        var pair = jwtTokenService.GenerateTokenPair(user, token.DeviceId);
        var newToken = CreateRefreshToken(user, token.DeviceId, pair, now, token.FamilyId);
        token.RevokedAt = now;
        token.ReplacedByTokenHash = newToken.TokenHash;
        db.RefreshTokens.Add(newToken);
        await db.SaveChangesAsync(ct);

        return Result.Success(ToAuthResponse(user, pair));
    }

    public async Task<Result<AuthResponse>> ActivateInviteAsync(ActivateInviteRequest request, CancellationToken ct)
    {
        var mobile = NormalizeMobile(request.Mobile);
        var now = clock.UtcNow;
        var user = await db.Users.Include(x => x.Devices).FirstOrDefaultAsync(x => x.MobileE164 == mobile, ct);
        if (user is null || user.InviteCodeHash is null || user.InviteExpiresAt is null)
            return Result.Failure<AuthResponse>(new Error("INVITE_INVALID", "كود الدعوة غلط أو انتهى. اطلب كود جديد من المدير."));

        if (user.InviteExpiresAt <= now || !passwordHasher.Verify(request.Code.Trim().ToUpperInvariant(), user.InviteCodeHash))
            return Result.Failure<AuthResponse>(new Error("INVITE_INVALID", "كود الدعوة غلط أو انتهى. اطلب كود جديد من المدير."));

        if (!IsValidPassword(request.Password))
            return Result.Failure<AuthResponse>(new Error("WEAK_PASSWORD", "Password must be at least 8 characters and contain a letter and a digit."));

        user.PasswordHash = passwordHasher.Hash(request.Password);
        user.Status = UserStatus.Active;
        user.InviteCodeHash = null;
        user.InviteExpiresAt = null;
        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        user.UpdatedAtUtc = now;

        Guid? deviceId = null;
        if (user.Role != UserRole.Owner)
        {
            if (string.IsNullOrWhiteSpace(request.DeviceFingerprint) || string.IsNullOrWhiteSpace(request.Platform))
                return Result.Failure<AuthResponse>(new Error("DEVICE_NOT_BOUND", "الحساب ده مربوط بموبايل تاني. اطلب من المدير يفك الربط."));

            var existing = user.Devices.FirstOrDefault(d => d.UnboundAt == null);
            if (existing is not null)
                return Result.Failure<AuthResponse>(new Error("DEVICE_NOT_BOUND", "الحساب ده مربوط بموبايل تاني. اطلب من المدير يفك الربط."));

            var device = new Device
            {
                OrganizationId = user.OrganizationId,
                UserId = user.Id,
                Platform = request.Platform.ToLowerInvariant(),
                DeviceFingerprint = request.DeviceFingerprint,
                BoundAt = now,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            db.Devices.Add(device);
            await db.SaveChangesAsync(ct);
            deviceId = device.Id;
        }

        var pair = jwtTokenService.GenerateTokenPair(user, deviceId);
        db.RefreshTokens.Add(CreateRefreshToken(user, deviceId, pair, now));
        await db.SaveChangesAsync(ct);

        return Result.Success(ToAuthResponse(user, pair));
    }

    public async Task<Result> LogoutAsync(string refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return Result.Success();
        var hash = jwtTokenService.HashToken(refreshToken);
        var token = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (token is not null && token.RevokedAt is null)
        {
            token.RevokedAt = clock.UtcNow;
            await db.SaveChangesAsync(ct);
        }
        return Result.Success();
    }

    private static RefreshToken CreateRefreshToken(User user, Guid? deviceId, TokenPair pair, DateTimeOffset now, string? familyId = null)
    {
        return new RefreshToken
        {
            OrganizationId = user.OrganizationId,
            UserId = user.Id,
            DeviceId = deviceId,
            TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(pair.RefreshToken))),
            FamilyId = familyId ?? Guid.NewGuid().ToString("N"),
            ExpiresAt = pair.RefreshExpiresAtUtc,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    private static AuthResponse ToAuthResponse(User user, TokenPair pair) => new(
        pair.AccessToken, pair.AccessExpiresAtUtc, pair.RefreshToken, pair.RefreshExpiresAtUtc,
        new AuthUserDto(user.Id, user.FullName, user.MobileE164, user.Role.ToString(), user.OrganizationId));

    private static string NormalizeMobile(string mobile)
    {
        var digits = new string((mobile ?? "").Where(char.IsDigit).ToArray());
        if (digits.StartsWith("0")) digits = "20" + digits[1..];
        if (digits.StartsWith("20")) return "+" + digits;
        if (digits.Length > 0) return "+" + digits;
        return string.Empty;
    }

    private static bool IsValidPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8) return false;
        return password.Any(char.IsLetter) && password.Any(char.IsDigit);
    }

    private static class SHA256
    {
        public static byte[] HashData(byte[] data) => System.Security.Cryptography.SHA256.HashData(data);
    }

    private static class Encoding
    {
        public static readonly System.Text.Encoding UTF8 = System.Text.Encoding.UTF8;
    }
}
