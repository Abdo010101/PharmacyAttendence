using PharmacyAttendance.Api.Tests.TestSupport;
using PharmacyAttendance.Infrastructure.Services;

namespace PharmacyAttendance.Api.Tests;

/// <summary>NFR-SEC-006 building block: a fixed-window limiter independent of the
/// per-account failed-login lockout (AC2).</summary>
public sealed class InMemoryRateLimiterTests
{
    [Fact]
    public void TryAcquire_AllowsUpToPermitLimit_ThenRejects()
    {
        var clock = new FakeDateTimeProvider { UtcNow = DateTimeOffset.UtcNow };
        var sut = new InMemoryRateLimiter(clock);

        for (var i = 0; i < 5; i++)
            Assert.True(sut.TryAcquire("k", 5, TimeSpan.FromMinutes(15)));

        Assert.False(sut.TryAcquire("k", 5, TimeSpan.FromMinutes(15)));
    }

    [Fact]
    public void TryAcquire_ResetsAfterWindowElapses()
    {
        var clock = new FakeDateTimeProvider { UtcNow = DateTimeOffset.UtcNow };
        var sut = new InMemoryRateLimiter(clock);

        for (var i = 0; i < 5; i++)
            Assert.True(sut.TryAcquire("k", 5, TimeSpan.FromMinutes(15)));
        Assert.False(sut.TryAcquire("k", 5, TimeSpan.FromMinutes(15)));

        clock.UtcNow = clock.UtcNow.AddMinutes(15).AddSeconds(1);

        Assert.True(sut.TryAcquire("k", 5, TimeSpan.FromMinutes(15)));
    }

    [Fact]
    public void TryAcquire_DifferentKeys_AreIndependent()
    {
        var clock = new FakeDateTimeProvider { UtcNow = DateTimeOffset.UtcNow };
        var sut = new InMemoryRateLimiter(clock);

        for (var i = 0; i < 5; i++)
            Assert.True(sut.TryAcquire("key-a", 5, TimeSpan.FromMinutes(15)));
        Assert.False(sut.TryAcquire("key-a", 5, TimeSpan.FromMinutes(15)));

        Assert.True(sut.TryAcquire("key-b", 5, TimeSpan.FromMinutes(15)));
    }
}
