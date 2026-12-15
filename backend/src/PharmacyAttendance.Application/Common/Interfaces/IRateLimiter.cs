namespace PharmacyAttendance.Application.Common.Interfaces;

/// <summary>Fixed-window request-volume limiter (NFR-SEC-006), independent of the
/// per-account failed-login lockout (AC2/ACCOUNT_LOCKED).</summary>
public interface IRateLimiter
{
    /// <summary>Returns true and consumes one permit if <paramref name="key"/> is under
    /// <paramref name="permitLimit"/> requests within the current <paramref name="window"/>;
    /// otherwise returns false without consuming a permit.</summary>
    bool TryAcquire(string key, int permitLimit, TimeSpan window);
}
