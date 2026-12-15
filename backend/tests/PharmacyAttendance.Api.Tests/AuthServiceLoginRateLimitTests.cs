using Microsoft.Extensions.Configuration;
using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Application.Features.Auth;
using PharmacyAttendance.Infrastructure.Persistence;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests;

/// <summary>NFR-SEC-006: "login 5/15 min per mobile", enforced in AuthService independent
/// of the per-IP policy (API-layer middleware, not exercised here) and the AC2 failed-attempt
/// account lockout (ACCOUNT_LOCKED), which only trips on wrong passwords.</summary>
public sealed class AuthServiceLoginRateLimitTests : IDisposable
{
    private readonly SqliteTestDbContextFactory _factory = new();
    private readonly FakeDateTimeProvider _clock = new() { UtcNow = DateTimeOffset.UtcNow };
    private readonly InMemoryRateLimiter _rateLimiter;

    public AuthServiceLoginRateLimitTests()
    {
        _rateLimiter = new InMemoryRateLimiter(_clock);
    }

    private AuthService CreateSut(AppDbContext db) =>
        new(db, new FakePasswordHasher(), new JwtTokenService(new ConfigurationBuilder().Build()), _clock, _rateLimiter);

    [Fact]
    public async Task LoginAsync_SixthAttemptForSameMobileWithinWindow_IsRateLimited()
    {
        await using var db = _factory.CreateContext();
        var sut = CreateSut(db);
        var request = new LoginRequest("+201000000099", "WrongPass1", null, null);

        for (var i = 0; i < 5; i++)
        {
            var result = await sut.LoginAsync(request, CancellationToken.None);
            Assert.True(result.IsFailure);
            Assert.NotEqual("RATE_LIMITED", result.Error.Code);
        }

        var sixth = await sut.LoginAsync(request, CancellationToken.None);

        Assert.True(sixth.IsFailure);
        Assert.Equal("RATE_LIMITED", sixth.Error.Code);
    }

    [Fact]
    public async Task LoginAsync_DifferentMobile_IsNotAffectedByAnotherMobilesLimit()
    {
        await using var db = _factory.CreateContext();
        var sut = CreateSut(db);

        for (var i = 0; i < 5; i++)
            await sut.LoginAsync(new LoginRequest("+201000000001", "WrongPass1", null, null), CancellationToken.None);

        var otherMobileResult = await sut.LoginAsync(new LoginRequest("+201000000002", "WrongPass1", null, null), CancellationToken.None);

        Assert.True(otherMobileResult.IsFailure);
        Assert.NotEqual("RATE_LIMITED", otherMobileResult.Error.Code);
    }

    [Fact]
    public async Task LoginAsync_AfterWindowElapses_IsAllowedAgain()
    {
        await using var db = _factory.CreateContext();
        var sut = CreateSut(db);
        var request = new LoginRequest("+201000000099", "WrongPass1", null, null);

        for (var i = 0; i < 5; i++)
            await sut.LoginAsync(request, CancellationToken.None);
        var limited = await sut.LoginAsync(request, CancellationToken.None);
        Assert.Equal("RATE_LIMITED", limited.Error.Code);

        _clock.UtcNow = _clock.UtcNow.AddMinutes(15).AddSeconds(1);

        var afterWindow = await sut.LoginAsync(request, CancellationToken.None);
        Assert.NotEqual("RATE_LIMITED", afterWindow.Error.Code);
    }

    public void Dispose() => _factory.Dispose();
}
